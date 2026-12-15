using System;
using Abp.Dependency;
using Abp.Extensions;

namespace Abp.Helpers;

public class TimeSpanHelper : ITimeSpanHelper, ITransientDependency
{
    public string Format(TimeSpan? span)
    {
        if (span == null) return "";

        return Format(span.Value);
    }

    public string Format(TimeSpan span)
    {

        if (span == TimeSpan.Zero)
        {
            return "未计时";
        }

        if (span.TotalSeconds < 1)
        {
            return span.Milliseconds + "毫秒";
        }

        if (span.TotalMinutes < 1)
        {
            return span.Seconds + "秒";
        }

        string format = "";

        if (span.Days > 0) format += span.Days + "天";

        if (span.Hours > 0) format += span.Hours + "小时";

        if (span.Minutes > 0) format += span.Minutes + "分";

        if (span.Seconds > 0) format += span.Seconds + "秒";

        return format;
    }

    public string Format(string span)
    {
        if (span.IsNullOrWhiteSpace()) return "";

        try
        {
            var timeSpan = TimeSpan.Parse(span);
            return Format(timeSpan);
        }
        catch (Exception)
        {
            return "";
        }
    }
}