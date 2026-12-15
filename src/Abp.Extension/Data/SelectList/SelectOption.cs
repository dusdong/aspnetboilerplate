using System.Collections.Generic;

namespace Abp.Data.SelectList;

/// <summary>
/// <nz-select> 组件使用
/// </summary>
public class SelectOption<T>
{
    public SelectOption(T value, string label)
    {
        Value = value;
        Label = label;
    }

    public T Value { get; set; } // nzValue
    public string Label { get; set; } // nzLabel
}

public class SelectOptionForGroup<T>
{
    public SelectOptionForGroup(string groupLabel, List<SelectOption<T>> options)
    {
        GroupLabel = groupLabel;
        Options = options;
    }

    public string GroupLabel { get; set; } // nzLabel for the group
    public List<SelectOption<T>> Options { get; set; } // List of options within the group
}
