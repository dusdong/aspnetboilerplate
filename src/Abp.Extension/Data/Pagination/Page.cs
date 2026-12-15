using System.Collections.Generic;
using System.Linq;

namespace Abp.Data.Pagination;

public class Page<T>
{
    public long CurrentPage { get; set; }
    public long TotalPages { get; set; }
    public long TotalItems { get; set; }
    public long ItemsPerPage { get; set; }
    public List<T> Items { get; set; }

    /// <summary>
    /// 空白构造函数
    /// </summary>
    public Page() { }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="source">source</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    public Page(IQueryable<T> source, int pageIndex, int pageSize)
    {
        TotalItems = source.Count();

        if (pageSize == 0)
        {
            TotalPages = 1;
            pageIndex = 1;
        }
        else
        {
            TotalPages = TotalItems / pageSize;

            if (TotalItems % pageSize > 0)
                TotalPages++;
        }

        ItemsPerPage = pageSize;
        CurrentPage = pageIndex;
        Items.AddRange(source.Skip(pageIndex * pageSize).Take(pageSize).ToList());
    }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="source">source</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    public Page(IList<T> source, int pageIndex, int pageSize)
    {
        TotalItems = source.Count();

        if (pageSize == 0)
        {
            TotalPages = 1;
            pageIndex = 1;
        }
        else
        {
            TotalPages = TotalItems / pageSize;

            if (TotalItems % pageSize > 0)
                TotalPages++;
        }

        ItemsPerPage = pageSize;
        CurrentPage = pageIndex;
        Items.AddRange(source.Skip(pageIndex * pageSize).Take(pageSize).ToList());
    }

    /// <summary>
    /// 将 IList 转换为 Page
    /// </summary>
    /// <param name="source"></param>
    public Page(IList<T> source)
    {
        TotalItems = source.Count();
        TotalPages = 1;

        ItemsPerPage = source.Count();
        CurrentPage = 1;
        Items = source.ToList();
    }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="source">source</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="totalCount">Total count</param>
    public Page(IEnumerable<T> source, int pageIndex, int pageSize, int totalCount)
    {
        TotalItems = totalCount;

        if (pageSize == 0)
        {
            TotalPages = 1;
            pageIndex = 1;
        }
        else
        {
            TotalPages = TotalItems / pageSize;

            if (TotalItems % pageSize > 0)
                TotalPages++;
        }

        ItemsPerPage = pageSize;
        CurrentPage = pageIndex;
        Items = source.ToList();
    }
}