using AutoMapper;

namespace Abp.AutoMapper.Converters;

public class BoolToIntConverter : ITypeConverter<bool, int>
{
    public int Convert(bool source, int destination, ResolutionContext context)
    {
        return System.Convert.ToBoolean(source) ? 1 : 0;
    }
}

public class IntToBoolConverter : ITypeConverter<int, bool>
{
    public bool Convert(int source, bool destination, ResolutionContext context)
    {
        return (System.Convert.ToInt32(source) == 1);
    }
}