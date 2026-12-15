using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Abp.Data.SelectList;

namespace Abp.Extensions;

/// <summary>
/// Enum 扩展
///
/// 获取 List<SelectListItem>
/// Enum.GetValues(typeof(OrderStatus)).Cast<OrderStatus>().Select(x => new SelectListItem<int>((int) x, x.GetText())).ToList()
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// 根据 Description 属性取得EnumName
    /// </summary>
    /// <param name="en"></param>
    /// <returns></returns>
    public static string GetText(this Enum en)
    {
        Type temType = en.GetType();
        MemberInfo[] memberInfos = temType.GetMember(en.ToString());
        if (memberInfos.Length > 0)
        {
            object[] objs = memberInfos[0].GetCustomAttributes(typeof(DescriptionAttribute), false);
            if (objs.Length > 0)
            {
                //取得 [Description("")] 属性的值
                return ((DescriptionAttribute)objs[0]).Description;
            }
            else
            {
                //取得 [Display(Name = "")] 属性的值
                objs = memberInfos[0].GetCustomAttributes(typeof(DisplayAttribute), false);
                return ((DisplayAttribute)objs[0]).Name;
            }
        }

        var text = en.ToString();
        return text == "0" ? "" : text;
    }

    /// <summary>
    /// 获取枚举的 Description
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        if (field != null)
        {
            var attr = Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) as DescriptionAttribute;
            if (attr != null)
            {
                return attr.Description;
            }
        }

        return value.ToString();
    }

    ///// <summary>
    ///// 将 string 转换成 Enum
    ///// </summary>
    ///// <typeparam name="T"></typeparam>
    ///// <param name="text"></param>
    ///// <returns></returns>
    //public static T ToEnum<T>(this string text)
    //{
    //    return (T)Enum.Parse(typeof(T), text, true);
    //}

    /// <summary>
    ///
    /// </summary>
    /// <param name="enumType"></param>
    /// <returns></returns>
    public static ICollection<SelectListItem<string>> ToSelectListItems(this Type enumType)
    {
        ICollection<SelectListItem<string>> items = new List<SelectListItem<string>>();

        foreach (int item in Enum.GetValues(enumType.GetType()))
        {
            //获取名称
            var text = Enum.GetName(enumType.GetType(), item);

            //取 Description 作为名称
            Type temType = enumType.GetType();
            MemberInfo[] memberInfos = temType.GetMember(item.ToString());
            if (memberInfos.Length > 0)
            {
                object[] objs = memberInfos[0].GetCustomAttributes(typeof(DescriptionAttribute), false);
                if (objs.Length > 0)
                {
                    text = ((DescriptionAttribute)objs[0]).Description;
                }
            }

            items.Add(new SelectListItem<string>()
            {
                Id = text,
                Name = item.ToString()
            });
        }

        return items;
    }
}
