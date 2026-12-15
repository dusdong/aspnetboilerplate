using AutoMapper;

namespace Abp.AutoMapper.Converters;

public class IntNullToIntConverter : ITypeConverter<int?, int>
{
    public int Convert(int? source, int destination, ResolutionContext context)
    {
        if (source == null)
            return 0;

        return source.Value;
    }
}