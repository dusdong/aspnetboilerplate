"""独立进程运行候选组合，核对回环 OTLP/HTTP 信号和关闭行为。"""
import json
import subprocess
import sys
import tempfile
import threading
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path


class Receiver(BaseHTTPRequestHandler):
    def do_POST(self):
        data = self.rfile.read(int(self.headers['Content-Length']))
        self.server.signals.append((self.path, data))
        self.send_response(200)
        self.send_header('Content-Type', 'application/x-protobuf')
        self.end_headers()


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def run(dll, preview, enabled):
    with ThreadingHTTPServer(('127.0.0.1', 0), Receiver) as receiver, tempfile.TemporaryDirectory() as tmp:
        receiver.signals = []
        thread = threading.Thread(target=receiver.serve_forever)
        thread.start()
        log = Path(tmp) / 'local.log'
        try:
            subprocess.run(['dotnet', dll, f'http://127.0.0.1:{receiver.server_port}', str(enabled), log],
                           check=True, timeout=60)
        finally:
            receiver.shutdown()
            thread.join()
        require(log.read_text().count('LocalEvent') == 1, '本地日志计数')
        if not enabled:
            require(not receiver.signals, '关闭时仍有导出')
            return
        signals = {'/v1/logs': b'', '/v1/traces': b'', '/v1/metrics': b''}
        for path, data in receiver.signals:
            require(path in signals and b'PrivateJobMarker' not in data, path)
            require(all(key in data for key in [b'CandidateCheck', b'106.test', b'isolated-local']), '服务身份 ' + path)
            if path == '/v1/metrics':
                require(data.count(b'candidate.requests') <= 1, '同次导出重复指标')
            signals[path] += data
        # OTLP Span.name 是第 5 个字段，检查完整名称以排除 instrumentation scope。
        traces = signals['/v1/traces']
        require(traces.count(b'\x2a\x08Hangfire') == int(preview), 'Hangfire 作业跨度')
        require(traces.count(b'\x2a\x0bApplication') == 1, '应用跨度')
        # LogRecord.body 只计正文，属性 EventName 也含同名标记。
        require(signals['/v1/logs'].count(b'\x2a\x0c\x0a\x0aLocalEvent') == 1, '远端日志')
        require(b'candidate.requests' in signals['/v1/metrics'], '应用指标')


if __name__ == '__main__':
    mode, directory = sys.argv[1:]
    require(mode in ('Stable', 'Original', 'HangfirePreview'), '未知模式')
    root = Path(directory)
    output = root / 'bin/Source106.Tests/release'
    preview = mode != 'Stable'
    for graph in [root / 'obj/Source106.Tests/project.assets.json', output / 'Source106.Tests.deps.json']:
        packages = json.loads(graph.read_text())['libraries']
        require(('OpenTelemetry.Instrumentation.Hangfire/1.22.0-beta.1' in packages) == preview, graph)
        require(preview or not any('-beta' in name.lower() for name in packages), graph)
        versions = ('1.8.1', '11.0.90', '1.11.1', '1.6.0') if mode == 'Original' else ('1.8.2', '11.0.103', '1.11.3', '1.6.1')
        for name, version in zip(('System.Linq.Dynamic.Core', 'HtmlSanitizer', 'AngleSharp', 'AngleSharp.Css'), versions):
            require(f'{name}/{version}' in packages, f'{graph} {name} {version}')
    require((output / 'OpenTelemetry.Instrumentation.Hangfire.dll').exists() == preview, '残留或缺少插桩文件')
    for enabled in (False, True):
        run(output / 'Source106.Tests.dll', preview, enabled)
    print(mode, '图、导出关闭、三信号与后台作业通过')
