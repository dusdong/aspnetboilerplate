using System.Collections.Generic;

namespace Abp.Data.Tree;

public class TreeItem<T>
{
    public T Id { get; set; }

    public string Name { get; set; }

    public bool IsParent { get; set; }

    public int Level { get; set; }

    public IEnumerable<TreeItem<T>> Children { get; set; }

}