using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.Data.Pagination;

/// <summary>
/// 参照 Mvc.Bootstrap.DataTables，去掉了 DataTablesOptions 参数，去掉了 JsonResult 依赖。
/// 1、增加了 IPagedList<T> 函数实现
/// 2、增加了 Page<T> 函数实现
/// </summary>
public class GridResult
{
    /// <summary>
    /// 查询到的数据
    /// </summary>
    public object[] Items { get; set; }

    /// <summary>
    /// 分页信息
    /// </summary>
    public PageInfo PageInfo { get; set; }


    public static GridResult<TRes> Create<T, TRes>(IQueryable<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, gridParam, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(IQueryable<T> sourceData, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, null, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(IEnumerable<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, gridParam, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(IEnumerable<T> sourceData, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, null, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(Page<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, gridParam, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(Page<T> sourceData, int currentPage, int pageSize, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, currentPage, pageSize, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(Page<T> sourceData, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, null, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(IPagedList<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, gridParam, transform);
    }

    public static GridResult<TRes> Create<T, TRes>(IPagedList<T> sourceData, Func<T, TRes> transform)
    {
        return new GridResult<T, TRes>(sourceData, null, transform);
    }
}

public class GridResult<T> : GridResult
{
}

public class GridResult<T, TRes> : GridResult<TRes>
{
    private readonly Func<T, TRes> _transform;

    public GridResult(IQueryable<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        Items = sourceData.Select(_transform).Cast<object>().ToArray();

        PageInfo = gridParam == null
            ? new PageInfo()
            : new PageInfo
            {
                CurrentPage = gridParam.CurrentPage,
                PageSize = gridParam.PageSize,
                Total = sourceData.Count()
            };
    }

    public GridResult(IEnumerable<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        Items = sourceData.Select(_transform).Cast<object>().ToArray();

        PageInfo = gridParam == null
            ? new PageInfo()
            : new PageInfo
            {
                CurrentPage = gridParam.CurrentPage,
                PageSize = gridParam.PageSize,
                Total = sourceData.Count()
            };
    }

    public GridResult(Page<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        if (sourceData.Items == null)
        {
            Items = new object[0];

            PageInfo = gridParam == null
                ? new PageInfo()
                : new PageInfo
                {
                    CurrentPage = gridParam.CurrentPage,
                    PageSize = gridParam.PageSize,
                    Total = 0
                };
        }
        else
        {
            Items = sourceData.Items.Select(_transform).Cast<object>().ToArray();

            PageInfo = gridParam == null
                ? new PageInfo()
                : new PageInfo
                {
                    CurrentPage = gridParam.CurrentPage,
                    PageSize = gridParam.PageSize,
                    Total = sourceData.TotalItems
                };
        }
    }

    public GridResult(Page<T> sourceData, int currentPage, int pageSize, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        if (sourceData.Items == null)
        {
            Items = new object[0];

            PageInfo = new PageInfo
            {
                CurrentPage = currentPage,
                PageSize = pageSize,
                Total = 0
            };
        }
        else
        {
            Items = sourceData.Items.Select(_transform).Cast<object>().ToArray();

            PageInfo = new PageInfo
            {
                CurrentPage = currentPage,
                PageSize = pageSize,
                Total = sourceData.TotalItems
            };
        }
    }

    public GridResult(IPagedList<T> sourceData, GridParam gridParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        Items = sourceData.Select(_transform).Cast<object>().ToArray();

        PageInfo = gridParam == null
            ? new PageInfo()
            : new PageInfo
            {
                CurrentPage = gridParam.CurrentPage,
                PageSize = gridParam.PageSize,
                Total = sourceData.Count()
            };

    }
}

/// <summary>
/// 页面信息
/// </summary>
public class PageInfo
{
    public int CurrentPage { get; set; }

    public int PageSize { get; set; }

    public long Total { get; set; }
}