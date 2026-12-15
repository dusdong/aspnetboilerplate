using AutoMapper;

namespace Abp.AutoMapper.Converters;

public class DecimalNullToDecimalConverter : ITypeConverter<decimal?, decimal>
{
    public decimal Convert(decimal? source, decimal destination, ResolutionContext context)
    {
        return source ?? 0;
    }
}