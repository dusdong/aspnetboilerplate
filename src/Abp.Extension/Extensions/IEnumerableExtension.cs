namespace Abp.Extensions;

/// <summary>
/// IEnumerable接口的扩展方法，支持它的实现类是List的情况
/// </summary>
public static class IEnumerableExtension
{
    // System.Linq 提供了此功能
    // public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> source,
    //     Func<TSource, TKey> keySelector)
    // {
    //     HashSet<TKey> seenKeys = new HashSet<TKey>();
    //     foreach (TSource element in source)
    //     {
    //         if (seenKeys.Add(keySelector(element)))
    //         {
    //             yield return element;
    //         }
    //     }
    // }

    //        public static void Insert<T>(this IEnumerable<T> collection, int index, T value)
    //        {
    //            if (collection == null)
    //            {
    //                collection = new List<T>();
    //            }

    //            (collection as List<T>).Insert(index, value);
    //        }
    //        /// <summary>
    //        /// 向集合中添加元素
    //        /// </summary>
    //        /// <typeparam name="T"></typeparam>
    //        /// <param name="collection"></param>
    //        /// <param name="value"></param>
    //        public static void Add<T>(this IEnumerable<T> collection, T value)
    //        {
    //            if (collection == null)
    //            {
    //                collection = new List<T>();
    //            }

    //            (collection as List<T>).Add(value);
    //        }
    //        /// <summary>
    //        /// 从集合中删除元素
    //        /// </summary>
    //        /// <typeparam name="T"></typeparam>
    //        /// <param name="collection"></param>
    //        /// <param name="value"></param>
    //        public static void Remove<T>(this IEnumerable<T> collection, T value)
    //        {
    //            (collection as List<T>).Remove(value);
    //        }
    //        /// <summary>
    //        /// 检索集合中是否包含某个元素
    //        /// </summary>
    //        /// <typeparam name="T"></typeparam>
    //        /// <param name="collection"></param>
    //        /// <param name="value"></param>
    //        /// <returns></returns>
    //        public static bool Contains<T>(this IEnumerable<T> collection, T value)
    //        {
    //            return (collection as List<T>).Contains(value);
    //        }
}