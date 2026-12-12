"""读取本测试接收器已解帧的 OTLP 样本，只解码断言需要的 Protobuf 字段。"""
import struct
import sys
from pathlib import Path


def fields(buffer):
    data = iter(buffer)

    def number(byte):
        value = byte & 127
        shift = 7
        while byte >= 128:
            byte = next(data)
            value |= (byte & 127) << shift
            shift += 7
        return value

    def read(size):
        return bytes(next(data) for _ in range(size))

    result = {}
    decode = {0: lambda: number(next(data)), 1: lambda: read(8),
              2: lambda: read(number(next(data))), 5: lambda: read(4)}
    for byte in data:
        key = number(byte)
        result.setdefault(key // 8, []).append(decode[key % 8]())
    return result


def first(obj, index):
    return obj.get(index, [b""])[0]


def attributes(items):
    result = {}
    for item in items:
        pair = fields(item)
        result[first(pair, 1).decode()] = first(fields(first(pair, 2)), 1).decode()
    return result


def records(folder):
    for path in sorted(folder.glob("*.pb")):
        raw = path.read_bytes()
        assert b"SensitiveMarker42" not in raw
        for item in fields(raw)[1]:
            resource = fields(item)
            identity = attributes(fields(first(resource, 1))[1])
            assert identity["service.name"] == "sample-app"
            assert identity["service.version"] == "1.2.3"
            assert identity["service.instance.id"] == "sample-instance"
            for scope in resource[2]:
                for entry in fields(scope).get(2, []):
                    yield path.stem, fields(entry)


def metric(snapshot, record):
    name = first(record, 1).decode()
    kind = next(k for k in (5, 7, 9) if k in record)
    total = 0
    for value in fields(first(record, kind))[1]:
        point = fields(value)
        labels = attributes(point.get(9 if kind == 9 else 7, []))
        if name in ("abp.http.duration", "abp.http.requests"):
            assert set(labels) == {"http.route", "http.request.method", "status.class"}
            assert labels["http.route"] in ("/inner", "/order/{id}")
            assert labels["http.request.method"] == "GET" and labels["status.class"] == "2xx"
            if kind == 9:
                assert struct.unpack("<d", first(point, 5))[0] > 0
        else:
            assert labels.keys() <= {"gc.heap.generation"}
        total += int.from_bytes(first(point, 4 if kind == 9 else 6), "little")
    snapshot[name] = total


def check(folder):
    spans = {}
    logs = []
    samples = {}
    for name, record in records(folder):
        if name.endswith("traces"):
            assert not record.keys() & {3, 11, 13}
            assert attributes(record.get(9, [])).keys() <= {
                "http.route", "http.request.method", "status.class", "db.operation.name", "exception.type"}
            spans[first(record, 2)] = record
        elif name.endswith("logs"):
            assert attributes(record[6])["ExceptionType"] == "System.Exception"
            logs.append(record)
        else:
            metric(samples.setdefault(name, {}), record)

    assert len(logs) == 1

    def one(name):
        found, = [item for item in spans.values() if first(item, 5) == name]
        return found

    server = one(b"GET /order/{id}")
    assert first(logs[0], 9) == first(server, 1) and first(logs[0], 10) == first(server, 2)
    assert first(one(b"Hangfire"), 1)
    custom = one(b"Application")
    outbound = spans[first(one(b"GET /inner"), 4)]
    assert first(outbound, 5) == b"HTTP GET"
    for child, parent in [(one(b"SQL"), custom), (outbound, custom), (custom, server),
                          (one(b"GET /inner"), outbound), (server, spans[first(server, 4)])]:
        assert first(child, 1) == first(parent, 1) and first(child, 4) == first(parent, 2)
    assert len(spans) == 7

    points = list(samples.values())
    assert all("abp.probe.count" not in sample for sample in points)
    assert "abp.http.requests" not in points[0]
    workload = next(sample for sample in points if sample.get("http.server.request.duration") == 2)
    health = next(sample for sample in points if sample.get("http.server.request.duration") == 6)
    for sample in (workload, health):
        assert sample["abp.http.requests"] == sample["abp.http.duration"] == 2
        assert sample["sample.count"] == 1
        for key in ("http.client.request.duration", "http.client.open_connections", "kestrel.active_connections",
                    "dotnet.gc.collections", "dotnet.process.memory.working_set", "dotnet.thread_pool.thread.count"):
            assert sample[key] > 0, key
    print(folder.parent.name, "已核对三信号身份、单条日志与七个跨度。请求总量 0/2/6，业务量 0/2/2")
    for sample in (workload, health):
        print({key: sample[key] for key in ("kestrel.active_connections", "http.client.request.duration",
              "dotnet.gc.collections", "dotnet.process.memory.working_set", "dotnet.thread_pool.thread.count")})


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("请开启断言")
    for protocol in ("http", "grpc"):
        root = Path(sys.argv[1]) / protocol
        check(root / "ok")
        for mode, expected in (("off", set()), ("logging", {"logs"}), ("telemetry", {"traces", "metrics"}),
                               ("probe", {"logs", "metrics", "traces"})):
            assert (root / mode).is_dir()
            assert {name.split("-")[1] for name, _ in records(root / mode)} == expected
        assert any(first(record, 1) == b"abp.probe.count" for _, record in records(root / "probe"))
