using System.Collections.Generic;

namespace Abp.Data.NgZorro;

public class TreeItem<T>
{
    /// <summary>
    /// 节点id
    /// </summary>
    public T Key { get; set; }

    /// <summary>
    /// 节点提示
    /// </summary>
    public string Title { get; set; }

    public bool IsLeaf { get; set; }

    /// <summary>
    /// 子节点列表数据
    /// </summary>
    public List<TreeItem<T>> Children { get; set; }

    /// <summary>
    /// 父级节点ID
    /// </summary>
    public T ParentId { get; set; }
}