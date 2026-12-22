// Copyright (c) dusdong
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace Abp.ComponentModel;

/// <summary>以逗号分隔设置项，读写均使用固定区域格式。</summary>
public class GenericListTypeConverter<T> : TypeConverter
{
    protected readonly TypeConverter typeConverter = TypeDescriptor.GetConverter(typeof(T));

    protected virtual string[] GetStringArray(string input) =>
        string.IsNullOrEmpty(input) ? [] : input.Split(',', StringSplitOptions.TrimEntries);

    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        // 派生类也参与类型判断，此时传入类型名称，实际转换时才传入原文。
        return sourceType == typeof(string)
            ? GetStringArray(sourceType.FullName).Any()
            : base.CanConvertFrom(context, sourceType);
    }

    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        var tokens = GetStringArray(text);
        ArgumentNullException.ThrowIfNull(tokens, "array");
        var items = new List<T>(tokens.Length);
        foreach (var token in tokens)
        {
            // 保留空字符串，只有转换结果为 null 时才略过该项。
            var item = typeConverter.ConvertFromInvariantString(token);
            if (item != null)
            {
                items.Add((T)item);
            }
        }

        return items;
    }

    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType != typeof(string) || value == null)
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        return string.Join(",", ((IList<T>)value).Select(item => Convert.ToString(item, CultureInfo.InvariantCulture)));
    }
}
