using System.Diagnostics.Metrics;
using Abp.HangFire;
using Xunit;

namespace Unified.Worker.Tests;

internal sealed class Metrics : IDisposable
{
    private readonly MeterListener _listener = new();
    private readonly List<(string Name, double Value, KeyValuePair<string, object?>[] Tags)> _samples = [];

    public Metrics()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == HangfireRuntimeTelemetry.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((i, value, tags, _) => _samples.Add((i.Name, value, tags.ToArray())));
        _listener.SetMeasurementEventCallback<double>((i, value, tags, _) => _samples.Add((i.Name, value, tags.ToArray())));
        _listener.Start();
    }

    public void Observe() => _listener.RecordObservableInstruments();

    public double Read(string instrument, string key, string expected)
    {
        var sample = Assert.Single(_samples, m => m.Name == instrument);
        var tag = Assert.Single(sample.Tags);
        Assert.Equal(key, tag.Key);
        Assert.Equal(expected, tag.Value);
        return sample.Value;
    }

    public void Dispose() => _listener.Dispose();
}
