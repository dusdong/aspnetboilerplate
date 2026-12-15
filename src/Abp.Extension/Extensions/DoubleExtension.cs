using System;

namespace Abp.Extensions;

public static class DoubleExtension
{
    public static string Format(this double dec, int digits = 2)
    {
        return string.Format("{0:n" + digits + "}", dec);
    }

    public static string Format(this double? dec, int digits = 2)
    {
        return (dec == null || dec == 0) ? "" : string.Format("{0:n" + digits + "}", dec);
    }

    public static double ToRound(this double dec, int digits)
    {
        if (dec < 0)
        {
            return Math.Round(dec + (double) (5 / Math.Pow(10, digits + 1)), digits, MidpointRounding.AwayFromZero);
        }
        else
        {
            return Math.Round(dec, digits, MidpointRounding.AwayFromZero);
        }
    }
}