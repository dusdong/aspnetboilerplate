using System;
using System.Collections.Generic;

namespace Abp.Data.Tree;

public class NzTreeNode<T>
{
    public string Title { get; set; }

    public T Key { get; set; }

    public string Icon { get; set; }

    public bool IsLeaf { get; set; }

    public bool Checked { get; set; }

    public List<NzTreeNode<T>> Children { get; set; }

    /// <summary>
    /// NzTree nzExpandedKeys 属性有bug
    /// https://github.com/NG-ZORRO/ng-zorro-antd/issues/5809
    /// </summary>
    [Obsolete]
    public bool Expanded { get; set; }
}