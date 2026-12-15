using System.Collections.Generic;

namespace Abp.Data.SelectList;

public class CascaderItem<T>
{
    public T Value { get; set; }

    public string Label { get; set; }

    public bool IsLeaf { get; set; }

    public List<CascaderItem<T>> Children { get; set; }

}