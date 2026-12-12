#nullable enable annotations
namespace Abp.OpenTelemetry;

internal static class Completion
{
    internal static object Invoke(Func<object[], object> target, object[] args, Action<bool> finish)
    {
        object value;
        try
        {
            value = target(args);
        }
        catch
        {
            finish(false);
            throw;
        }

        // ValueTask 可能只允许消费一次，将调用者与观察者接到同一 Task。
        if (value is ValueTask pending)
        {
            var shared = pending.AsTask();
            Observe(shared, finish);
            return new ValueTask(shared);
        }
        if (value?.GetType() is { IsGenericType: true } type && type.GetGenericTypeDefinition() == typeof(ValueTask<>))
            return typeof(Completion).GetMethod(nameof(Wrap), System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static).MakeGenericMethod(type.GenericTypeArguments).Invoke(null, [value, finish]);
        if (value is Task task)
            Observe(task, finish);
        else
            finish(true);
        return value;
    }

    private static ValueTask<T> Wrap<T>(ValueTask<T> pending, Action<bool> finish)
    {
        var shared = pending.AsTask();
        Observe(shared, finish);
        return new ValueTask<T>(shared);
    }

    private static void Observe(Task task, Action<bool> finish) =>
        _ = task.ContinueWith(t => finish(t.IsCompletedSuccessfully), CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
