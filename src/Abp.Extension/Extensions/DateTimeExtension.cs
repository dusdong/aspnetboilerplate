using System;

namespace Abp.Extensions;

public static class DateTimeExtension
{
    public static string Format(this DateTime dt, int length = 0)
    {
        switch (length)
        {
            case 8:
                return dt.ToString("yyyyMMdd");

            case 10:
                return dt.ToString("yyyy-MM-dd");

            case 11:
                return dt.ToString("yyyy年M月d日");

            case 12:
                return string.Format("{0:yyyyMMddHHmm}", dt);

            case 14:
                return string.Format("{0:yyyyMMddHHmmss}", dt);

            case 16:
                return string.Format("{0:yyyy-MM-dd HH:mm}", dt);

            default:
                return string.Format("{0:yyyy-MM-dd HH:mm:ss}", dt);
        }
    }

    public static string Format(this DateTime? dt, int length = 0)
    {
        if (dt == null) return "";

        switch (length)
        {
            case 8:
                return dt.Value.ToString("yyyyMMdd");

            case 10:
                return dt.Value.ToString("yyyy-MM-dd");

            case 11:
                return dt.Value.ToString("yyyy年M月d日");

            case 16:
                return string.Format("{0:yyyy-MM-dd HH:mm}", dt);

            default:
                return string.Format("{0:yyyy-MM-dd HH:mm:ss}", dt);
        }
    }

    /// <summary>
    /// 获取本周的周一（以周一为一周的第一天）
    /// </summary>
    public static DateTime FirstDayOfWeek(this DateTime dt)
    {
        // 如果当前是周日，则向前推6天，否则根据与周一的差值调整
        var diff = (dt.DayOfWeek == DayOfWeek.Sunday) ? -6 : (DayOfWeek.Monday - dt.DayOfWeek);
        return dt.AddDays(diff);
    }

    /// <summary>
    /// 获取本周的周日（以周一为一周的第一天，周日为最后一天）
    /// </summary>
    public static DateTime LastDayOfWeek(this DateTime dt)
    {
        // 如果当前是周日则返回当前日期，否则向后推至本周周日
        var diff = (dt.DayOfWeek == DayOfWeek.Sunday) ? 0 : (7 - (int)dt.DayOfWeek);
        return dt.AddDays(diff);
    }

    /// <summary>
    /// 获取本月的第一天
    /// </summary>
    public static DateTime FirstDayOfMonth(this DateTime dt)
    {
        return new DateTime(dt.Year, dt.Month, 1);
    }

    /// <summary>
    /// 获取本月的最后一天
    /// </summary>
    public static DateTime LastDayOfMonth(this DateTime dt)
    {
        var days = DateTime.DaysInMonth(dt.Year, dt.Month);
        return new DateTime(dt.Year, dt.Month, days);
    }

    /// <summary>
    /// 获取当天的最后一刻，精确到 100 纳秒（1 Tick）
    /// </summary>
    public static DateTime EndOfDay(this DateTime dt)
    {
        return dt.Date.AddDays(1).AddTicks(-1);
    }
}
