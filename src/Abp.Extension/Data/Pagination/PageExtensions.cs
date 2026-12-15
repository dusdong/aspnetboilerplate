using System;
using System.Linq;
using Abp.AutoMapper;

namespace Abp.Data.Pagination
{
    public static class PageExtensions
    {
        /// <summary>
        /// 将 Page<TSource> 映射为 Page<TResult>，支持自定义映射函数。
        /// </summary>
        public static Page<TResult> MapTo<TResult, TSource>(this Page<TSource> page, Func<TSource, TResult> mapFunc)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            if (mapFunc == null) throw new ArgumentNullException(nameof(mapFunc));

            return new Page<TResult>
            {
                CurrentPage = page.CurrentPage,
                TotalPages = page.TotalPages,
                TotalItems = page.TotalItems,
                ItemsPerPage = page.ItemsPerPage,
                Items = page.Items?.Select(mapFunc).ToList()
            };
        }

        /// <summary>
        /// 将 Page<TSource> 映射为 Page<TResult>，要求已配置 AutoMapper 的 MapTo<TResult> 扩展方法。
        /// </summary>
        public static Page<TResult> MapTo<TResult, TSource>(this Page<TSource> page)
        {
            return page.MapTo(item => item.MapTo<TResult>());
        }
    }
}
