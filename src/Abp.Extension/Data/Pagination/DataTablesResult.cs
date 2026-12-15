using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.Data.Pagination;

/// <summary>
/// 参照 Mvc.Bootstrap.DataTables，去掉了 DataTablesOptions 参数，去掉了 JsonResult 依赖。
/// 1、增加了 IPagedList<T> 函数实现
/// 2、增加了 Page<T> 函数实现
/// </summary>
public class DataTablesResult
{
    /// <summary>
    /// 第几次读取
    /// </summary>
    public int draw { get; set; }

    /// <summary>
    /// 总行数
    /// </summary>
    public long recordsTotal { get; set; }

    /// <summary>
    /// 过滤后的行数
    /// </summary>
    public long recordsFiltered { get; set; }

    /// <summary>
    /// 查询到的数据
    /// </summary>
    public object[] data { get; set; }


    public static DataTableResult<TRes> Create<T, TRes>(IQueryable<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        return new DataTableResult<T, TRes>(sourceData, dataTableParam, transform);
    }

    public static DataTableResult<TRes> Create<T, TRes>(IList<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        return new DataTableResult<T, TRes>(sourceData, dataTableParam, transform);
    }

    public static DataTableResult<TRes> Create<T, TRes>(Page<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        return new DataTableResult<T, TRes>(sourceData, dataTableParam, transform);
    }

    public static DataTableResult<TRes> Create<T, TRes>(IPagedList<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        return new DataTableResult<T, TRes>(sourceData, dataTableParam, transform);
    }
}

public class DataTableResult<T> : DataTablesResult
{
}

public class DataTableResult<T, TRes> : DataTableResult<TRes>
{
    private readonly Func<T, TRes> _transform;

    public DataTableResult(IQueryable<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        this.data = sourceData.Select(_transform).Cast<object>().ToArray();
        recordsTotal = sourceData.Count();
        recordsFiltered = recordsTotal;
        draw = dataTableParam.draw;
    }

    public DataTableResult(IList<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        this.data = sourceData.Select(_transform).Cast<object>().ToArray();
        recordsTotal = sourceData.Count();
        recordsFiltered = recordsTotal;
        draw = dataTableParam.draw;
    }

    public DataTableResult(Page<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        if (sourceData.Items == null)
        {
            data = new object[0];
            recordsTotal = 0;
            recordsFiltered = 0;
        }
        else
        {
            data = sourceData.Items.Select(_transform).Cast<object>().ToArray();
            recordsTotal = sourceData.TotalItems;
            recordsFiltered = recordsTotal;
        }
        draw = dataTableParam.draw;
    }

    public DataTableResult(IPagedList<T> sourceData, IDataTablesParam dataTableParam, Func<T, TRes> transform)
    {
        _transform = transform;
        //var properties = typeof(TRes).GetProperties();

        this.data = sourceData.Select(_transform).Cast<object>().ToArray();
        recordsTotal = sourceData.TotalCount;
        recordsFiltered = recordsTotal;
        draw = dataTableParam.draw;
    }
}