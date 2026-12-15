using System.Collections.Generic;
using Abp.Extensions;

namespace Abp.Data.Pagination;

public class GridParam
{
    private int _pageSize;
    private int _currentPage;
    public int Skip { get; set; }

    public int Take { get; set; }

    public int PageSize
    {
        get
        {
            if (Take > 0) _pageSize = Take;

            return _pageSize;
        }
        set { _pageSize = value; }
    }

    public int CurrentPage
    {
        get
        {
            if (Take > 0) _currentPage = Skip / Take + 1;

            return _currentPage;
        }
        set { _currentPage = value; }
    }

    public string SearchScope { get; set; }

    public string SearchKey { get; set; }

    public string SortField { get; set; }

    public bool IsAsc { get; set; }

    public List<SortDescriptor> Sort { get; set; }
}

public class SortDescriptor
{
    public string Field { get; set; }
    public string Dir { get; set; }
}

public static class GridParamExtensions
{
    public static string GetOrderBy(this GridParam param)
    {
        var orderBy = "";

        if (param.Sort != null && param.Sort.Count > 0)
        {
            orderBy = " Order By ";
            for (var i = 0; i < param.Sort.Count; i++)
            {
                if (i > 0) orderBy += ",";

                var item = param.Sort[i];
                orderBy += item.Field + " " + (item.Dir ?? "");
            }
        }
        else if (!param.SortField.IsNullOrEmpty())
        {
            orderBy = " Order By " + param.SortField;

            if (!param.IsAsc) orderBy += " DESC";
        }
        else
        {
            orderBy = "";
        }

        return orderBy;
    }
}