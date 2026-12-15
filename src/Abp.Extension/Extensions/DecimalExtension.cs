using System;
using System.Text.RegularExpressions;
using Abp.UI;

namespace Abp.Extensions;

public static class DecimalExtension
{
    public static string Format(this decimal dec, int digits = 2, bool hideZero = false)
    {
        if (hideZero && dec == 0) return "";

        return string.Format("{0:n" + digits + "}", dec);
    }

    public static string Format(this decimal? dec, int digits = 2, bool hideZero = false)
    {
        if (hideZero && (dec == null || dec == 0)) return "";

        return (dec == null) ? "" : string.Format("{0:n" + digits + "}", dec);
    }

    public static decimal Round(this decimal dec, int digits)
    {
        if (dec < 0)
        {
            return Math.Round(dec + (decimal) (5 / Math.Pow(10, digits + 1)), digits, MidpointRounding.AwayFromZero);
        }
        else
        {
            return Math.Round(dec, digits, MidpointRounding.AwayFromZero);
        }
    }

    public static string ToRmb(this decimal number)
    {
        var s = number.ToString("#L#E#D#C#K#E#D#C#J#E#D#C#I#E#D#C#H#E#D#C#G#E#D#C#F#E#D#C#.0B0A");
        var d = Regex.Replace(s, @"((?<=-|^)[^1-9]*)|((?'z'0)[0A-E]*((?=[1-9])|(?'-z'(?=[F-L\.]|$))))|((?'b'[F-L])(?'z'0)[0A-L]*((?=[1-9])|(?'-z'(?=[\.]|$))))", "${b}${z}");
        var r = Regex.Replace(d, ".", m => "负元空零壹贰叁肆伍陆柒捌玖空空空空空空空分角拾佰仟万亿兆京垓秭穰"[m.Value[0] - '-'].ToString());
        if (r.EndsWith("元"))
            r += "整";
        return r;
    }

    public static bool Equal(this decimal number1, decimal number2, int digits = 2)
    {
        switch (digits)
        {
            case 0:
                return Math.Abs(number1 - number2) < 1m;
            case 1:
                return Math.Abs(number1 - number2) < 0.1m;
            case 2:
                return Math.Abs(number1 - number2) < 0.01m;
            case 3:
                return Math.Abs(number1 - number2) < 0.001m;
            case 4:
                return Math.Abs(number1 - number2) < 0.0001m;
            case 5:
                return Math.Abs(number1 - number2) < 0.00001m;
            case 6:
                return Math.Abs(number1 - number2) < 0.000001m;
            case 7:
                return Math.Abs(number1 - number2) < 0.0000001m;
            case 8:
                return Math.Abs(number1 - number2) < 0.00000001m;
            case 9:
                return Math.Abs(number1 - number2) < 0.000000001m;
            case 10:
                return Math.Abs(number1 - number2) < 0.0000000001m;

            default:
                throw new UserFriendlyException("超出Equal的比较范围");
        }
    }
}