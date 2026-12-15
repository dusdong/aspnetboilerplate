using AutoMapper;

namespace Abp.AutoMapper.Converters;

public class BoolToStringConverter : ITypeConverter<bool, string>
{
    public string Convert(bool source, string destination, ResolutionContext context)
    {
        return System.Convert.ToBoolean(source) ? "1" : "0";
    }
}

public class StringToBoolConverter : ITypeConverter<string, bool>
{
    public bool Convert(string source, bool destination, ResolutionContext context)
    {
        return (System.Convert.ToString(source) == "1");
    }
}