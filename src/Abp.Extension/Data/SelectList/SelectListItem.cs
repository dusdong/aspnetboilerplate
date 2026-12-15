using System.Collections.Generic;
using System.Linq;

namespace Abp.Data.SelectList;

public class SelectListItemForGroup<T> : SelectListItem<T>
{
    public T GroupId { get; set; }

    public string GroupName { get; set; }

    public SelectListItemForGroup()
    {
    }

    public SelectListItemForGroup(T groupId, string groupName, T id, string name, bool selected = false)
    {
        GroupId = groupId;
        GroupName = groupName;
        Id = id;
        Name = name;
        Selected = selected;
    }

    public SelectListItemForGroup(T groupId, T id, string name, bool selected = false)
    {
        GroupId = groupId;
        Id = id;
        Name = name;
        Selected = selected;
    }
}

public class SelectListItem<T>
{
    public T Id { set; get; }

    public string Name { set; get; }

    public string Description { get; set; }

    public bool Selected { set; get; }

    public SelectListItem()
    {
    }

    public SelectListItem(T id, string name, bool selected = false, string description = "")
    {
        Id = id;
        Name = name;
        Selected = selected;
        Description = description;
    }

    public SelectListItem(T id, string name, string description, bool selected = false)
    {
        Id = id;
        Name = name;
        Description = description;
        Selected = selected;
    }
}

public interface ISelectListItem<TKey>
{
    TKey Id { get; set; }
    string Name { get; set; }
}

public static class SelectListItemExtensions
{
    /// <summary>
    /// 将 ISelectListItem 接口，转换为 SelectListItem
    /// </summary>

    #region int key

    public static ICollection<SelectListItem<int>> ToSelectListItems(this IEnumerable<ISelectListItem<int>> souce, IEnumerable<int> selectIds = null)
    {
        return souce.Select(
            item => new SelectListItem<int>
            {
                Id = item.Id,
                Name = item.Name,
                Selected = selectIds != null && (from s in selectIds where s == item.Id select s).Any()
            }).ToList();
    }

    public static ICollection<SelectListItem<int>> ToSelectListItems(this IEnumerable<ISelectListItem<int>> souce, int id)
    {
        return souce.Select(
            item => new SelectListItem<int>
            {
                Id = item.Id,
                Name = item.Name,
                Selected = item.Id == id
            }).ToList();
    }

    #endregion

    #region string key

    public static ICollection<SelectListItem<string>> ToSelectListItems(this IEnumerable<ISelectListItem<string>> souce, IEnumerable<string> selectIds = null)
    {
        return souce.Select(
            item => new SelectListItem<string>
            {
                Id = item.Id,
                Name = item.Name,
                Selected = selectIds != null && (from s in selectIds where s == item.Id select s).Any()
            }).ToList();
    }

    public static ICollection<SelectListItem<string>> ToSelectListItems(this IEnumerable<ISelectListItem<string>> souce, string id)
    {
        return souce.Select(
            item => new SelectListItem<string>
            {
                Id = item.Id,
                Name = item.Name,
                Selected = item.Id == id
            }).ToList();
    }

    #endregion

    /// <summary>
    /// 取得 选中的 ids
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>

    #region int key

    public static IEnumerable<int> GetSelectedId(this IEnumerable<SelectListItem<int>> source)
    {
        return from s in source where s.Selected select s.Id;
    }

    public static int GetSelectedCount(this IEnumerable<SelectListItem<int>> source)
    {
        return (from s in source where s.Selected select s).Count();
    }

    #endregion

    #region string key

    public static IEnumerable<string> GetSelectedId(this IEnumerable<SelectListItem<string>> source)
    {
        return from s in source where s.Selected select s.Id;
    }

    public static int GetSelectedCount(this IEnumerable<SelectListItem<string>> source)
    {
        return (from s in source where s.Selected select s).Count();
    }

    #endregion
}