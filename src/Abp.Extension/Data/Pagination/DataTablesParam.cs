using System;
using System.Collections.Generic;

namespace Abp.Data.Pagination;

// DataTables 传入参数
public class DataTablesParam : IDataTablesParam
{
    public int draw { get; set; }

    public List<Column> columns;

    public List<OrderBy> order;

    public int start;

    public int length;

    public SearchBy search;

    public int PageIndex
    {
        get { return length == 0 ? 0 : start / length; }
        set { }
    }

    public int PageSize
    {
        get { return length; }
        set { }
    }

}

// 列定义
public class Column
{
    public string data;
    public string name;   // 列名
    public bool searchable;      // 是否可排序
    public bool orderable;    // 是否可搜索
    public SearchBy search; // 搜索串
}

// 查询内容
public class SearchBy
{
    public string value;
    public bool regex;
}

// 排序列
public class OrderBy
{
    public int column;
    public string dir;
}

public static class DataTablesParamExtensions
{
    public static string GetOrderBy(this DataTablesParam param)
    {
        string orderBy = "";

        if (param.order.Count > 0)
        {
            foreach (var order in param.order)
            {
                orderBy += String.Format("{0} {1},", param.columns[order.column].data, order.dir);
            }

            orderBy = " Order by " + orderBy.Substring(0, orderBy.Length - 1);
        }
        else
        {
            orderBy = "";
        }

        return orderBy;
    }

}