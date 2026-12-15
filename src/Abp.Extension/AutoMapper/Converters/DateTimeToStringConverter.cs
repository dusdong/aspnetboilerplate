using System;
using Abp.Extensions;
using AutoMapper;

namespace Abp.AutoMapper.Converters;

public class DateTimeToStringConverter : ITypeConverter<DateTime, string>
{
    public string Convert(DateTime source, string destination, ResolutionContext context)
    {
        return source.Format();
    }
}

public class DateTimeNullToStringConverter : ITypeConverter<DateTime?, string>
{
    public string Convert(DateTime? source, string destination, ResolutionContext context)
    {
        if (source == null) return "";

        return source.Format();
    }
}

public class StringToDateTimeConverter : ITypeConverter<string, DateTime>
{
    public DateTime Convert(string source, DateTime destination, ResolutionContext context)
    {
        return source.ToDateTime().Value;
    }
}

public class StringToDateTimeNullConverter : ITypeConverter<string, DateTime?>
{
    public DateTime? Convert(string source, DateTime? destination, ResolutionContext context)
    {
        if (source == null) return null;

        return source.ToDateTime();
    }
}