using System;

namespace Abp.Helpers;

public interface ITimeSpanHelper
{
    string Format(TimeSpan? span);

    string Format(TimeSpan span);

    string Format(string span);
}