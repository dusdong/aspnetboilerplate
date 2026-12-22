// Copyright (c) dusdong
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Abp.ComponentModel;

namespace Abp.Helpers;

public class CommonHelper
{
    public static string EnsureSubscriberEmailOrThrow(string email)
    {
        var address = EnsureMaximumLength(email?.Trim(), 255);
        return IsValidEmail(address) ? address : throw new Exception("Email is not valid.");
    }

    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var address = email.Trim();
        var separator = address.IndexOf('@');
        if (separator <= 0 || separator == address.Length - 1)
        {
            return false;
        }

        // 本地部分允许 Unicode 单词字符。点只能分隔非空段。
        var local = address[..separator];
        if (!Regex.IsMatch(local, @"\A[\w!#$%&'*+/=?^`{|}~-]+(?:\.[\w!#$%&'*+/=?^`{|}~-]+)*\z"))
        {
            return false;
        }

        var host = address[(separator + 1)..];
        if (host.StartsWith('[') && host.EndsWith(']'))
        {
            var octets = host[1..^1].Split('.');
            return octets.Length == 4 && octets.All(octet =>
                Regex.IsMatch(octet, @"\A(?:[01]?\d{1,2}|2[0-4]\d|25[0-5])\z"));
        }

        var labels = host.Split('.');
        return labels.Length > 1 && labels.All(label =>
            label.Length is > 0 and <= 63 && label[0] != '-' && label[^1] != '-' &&
            Regex.IsMatch(label, @"\A[a-zA-Z0-9-]+\z", RegexOptions.IgnoreCase));
    }

    public static bool IsValidIpAddress(string ipAddress) => IPAddress.TryParse(ipAddress, out _);

    public static string GenerateRandomDigitCode(int length) =>
        length <= 0 ? string.Empty : RandomNumberGenerator.GetString("0123456789", length);

    public static int GenerateRandomInteger(int min = 0, int max = int.MaxValue)
    {
        // 保留相等边界的结果以及逆序边界的异常参数名。
        return min < max ? RandomNumberGenerator.GetInt32(min, max) : Random.Shared.Next(min, max);
    }

    public static string EnsureMaximumLength(string str, int maxLength, string postfix = null) =>
        string.IsNullOrEmpty(str) || str.Length <= maxLength ? str : str.Substring(0, maxLength) + postfix;

    public static string EnsureNumericOnly(string str) =>
        string.Concat(EnsureNotNull(str).Where(char.IsDigit));

    public static string EnsureNotNull(string str) => str ?? string.Empty;

    public static bool AreNullOrEmpty(params string[] stringsToValidate) =>
        Array.Exists(stringsToValidate, string.IsNullOrEmpty);

    public static bool ArraysEqual<T>(T[] a1, T[] a2) =>
        ReferenceEquals(a1, a2) || (a1 != null && a2 != null && a1.SequenceEqual(a2));

    public static void SetProperty(object instance, string propertyName, object value)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(propertyName);

        var type = instance.GetType();
        var property = type.GetProperty(propertyName)
            ?? throw new Exception($"No property '{propertyName}' found on the instance of type '{type}'.");
        if (!property.CanWrite)
        {
            throw new Exception($"The property '{propertyName}' on the instance of type '{type}' does not have a setter.");
        }

        var target = property.PropertyType;
        // 兼容原有赋值顺序。输入为基类而属性为派生类时，交由反射报告赋值错误。
        var assignDirectly = value == null || value.GetType().IsAssignableFrom(target);
        property.SetValue(instance, assignDirectly ? value : To(value, target));
    }

    public static TypeConverter GetNopCustomTypeConverter(Type type) => type switch
    {
        _ when type == typeof(List<int>) => new GenericListTypeConverter<int>(),
        _ when type == typeof(List<decimal>) => new GenericListTypeConverter<decimal>(),
        _ when type == typeof(List<string>) => new GenericListTypeConverter<string>(),
        _ => TypeDescriptor.GetConverter(type)
    };

    public static object To(object value, Type destinationType) =>
        To(value, destinationType, CultureInfo.InvariantCulture);

    public static object To(object value, Type destinationType, CultureInfo culture)
    {
        if (value == null)
        {
            return null;
        }

        // 自定义目标转换器优先，即使值本身已经可以赋给目标类型。
        var input = value.GetType();
        var reader = GetNopCustomTypeConverter(destinationType);
        if (reader.CanConvertFrom(input))
        {
            return reader.ConvertFrom(null, culture, value);
        }

        var writer = GetNopCustomTypeConverter(input);
        if (writer.CanConvertTo(destinationType))
        {
            return writer.ConvertTo(null, culture, value, destinationType);
        }

        if (value is int number && destinationType.IsEnum)
        {
            return Enum.ToObject(destinationType, number);
        }

        return destinationType.IsInstanceOfType(value) ? value : Convert.ChangeType(value, destinationType, culture);
    }

    public static T To<T>(object value) => (T)To(value, typeof(T));

    public static string ConvertEnum(string str)
    {
        var result = new StringBuilder(str.Length);
        foreach (var character in str)
        {
            if (char.ToLower(character, CultureInfo.CurrentCulture) != character)
            {
                result.Append(' ');
            }

            result.Append(character);
        }

        return result.ToString();
    }

    public static void SetTelerikCulture()
    {
        var culture = new CultureInfo("en-US");
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public static void DeleteDirectory(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw new ArgumentNullException();
        }

        if (path.Contains('\0'))
        {
            throw new ArgumentException("Null character in path.", path);
        }

        // 去掉尾部分隔符，避免平台将目录链接当作其目标目录递归删除。
        var directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (Exception error) when (error is UnauthorizedAccessException or (IOException and not DirectoryNotFoundException))
        {
            // 仅对可能短暂占用的路径重试一次，递归及目录链接处理交给平台。
            Directory.Delete(directory, recursive: true);
        }
    }

    public static int GetDifferenceInYears(DateTime startDate, DateTime endDate)
    {
        var years = endDate.Year - startDate.Year;
        // 把终点放回起始年份比较，保留闰日和时分秒对周年边界的影响。
        return endDate.AddYears(-years) < startDate ? years - 1 : years;
    }
}
