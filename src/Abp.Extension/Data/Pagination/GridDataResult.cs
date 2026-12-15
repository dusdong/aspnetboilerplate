using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.Data.Pagination;

/// <summary>
/// Kendo Grid Data，参照 GridResult
/// </summary>
public class GridDataResult
{
    /// <summary>
    /// 查询到的数据
    /// </summary>
    public object[] Data { get; set; }

    /// <summary>
    /// 总行数
    /// </summary>
    public long Total { get; set; }

    public static GridDataResult<TRes> Create<T, TRes>(Page<T> sourceData, Func<T, TRes> transform)
    {
        return new GridDataResult<T, TRes>(sourceData, transform);
    }
}

public class GridDataResult<T> : GridDataResult
{
    /// <summary>
    /// 查询到的数据
    /// </summary>
    public new T[] Data { get; set; }

    public GridDataResult()
    {
        this.Data = Array.Empty<T>();
    }

    public GridDataResult(List<T> list)
    {
        this.Data = list.ToArray();
        this.Total = list.Count;
    }
}

public class GridDataResult<T, TRes> : GridDataResult<TRes>
{
    private readonly Func<T, TRes> _transform;

    public GridDataResult(IQueryable<T> sourceData, Func<T, TRes> transform)
    {
        _transform = transform;

        Data = sourceData.Select(_transform).ToArray();

        Total = sourceData.Count();
    }

    public GridDataResult(IEnumerable<T> sourceData, Func<T, TRes> transform)
    {
        _transform = transform;

        Data = sourceData.Select(_transform).ToArray();

        Total = sourceData.Count();
    }

    public GridDataResult(Page<T> sourceData, Func<T, TRes> transform)
    {
        _transform = transform;

        if (sourceData.Items == null)
        {
            Data = new TRes[0];

            Total = 0;
        }
        else
        {
            Data = sourceData.Items.Select(_transform).ToArray();

            Total = sourceData.TotalItems;
        }
    }

    public GridDataResult(IPagedList<T> sourceData, Func<T, TRes> transform)
    {
        _transform = transform;

        Data = sourceData.Select(_transform).ToArray();

        Total = sourceData.Count();
    }
}