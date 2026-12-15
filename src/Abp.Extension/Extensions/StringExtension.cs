﻿using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Abp.Extensions;

public static class StringExtension
{
    /// <summary>
    /// 将 八位数字 00000000 格式化为日期
    /// </summary>
    /// <param name="date"></param>
    /// <param name="separator"></param>
    /// <returns></returns>
    public static string DateFormat(this string date, string separator = "-")
    {
        if (date.IsNullOrWhiteSpace()) return "";

        var value = date.Trim();

        if (value.Length == 8)
        {
            switch (separator)
            {
                case "年":
                case "月":
                case "日":
                    value = value.Left(4) + '年' + value.Substring(4, 2) + '月' + value.Right(2) + '日';
                    break;

                default:
                    value = value.Left(4) + '-' + value.Substring(4, 2) + '-' + value.Right(2);
                    break;
            }
        }

        return value;
    }

    public static bool IsDate(this string date)
    {
        if (date == null) return false;

        date = date.Trim();

        if (date == "") return false;

        if (date.Length == 8) date = date.DateFormat();

        return DateTime.TryParse(date, out _);
    }

    /// <summary>
    /// 判断字符串是否是数字
    /// </summary>
    /// <param name="number"></param>
    /// <returns></returns>
    public static bool IsNumber(this string number)
    {
        var rex = new System.Text.RegularExpressions.Regex(@"^\d+$");

        return rex.IsMatch(number);
    }

    public static int ToInt(this string str)
    {
        int num;

        try
        {
            int.TryParse(str, out num);
        }
        catch (Exception)
        {
            num = 0;
        }

        return num;
    }

    public static int? ToIntNullable(this string str)
    {
        int num;

        try
        {
            int.TryParse(str, out num);
        }
        catch (Exception)
        {
            return null;
        }

        return num;
    }

    public static long ToLong(this string str)
    {
        long num;

        try
        {
            long.TryParse(str, out num);
        }
        catch (Exception)
        {
            num = 0;
        }

        return num;
    }

    public static decimal ToDecimal(this string str)
    {
        decimal num;

        try
        {
            decimal.TryParse(str, out num);
        }
        catch (Exception)
        {
            num = 0;
        }

        return num;
    }

    public static double ToDouble(this string str)
    {
        double num;

        try
        {
            double.TryParse(str, out num);
        }
        catch (Exception)
        {
            num = 0;
        }

        return num;
    }

    /// <summary>
    /// 将字符串转换为 DateTime?，支持多种日期格式以及 Excel 序列号（包括小数部分）。
    /// </summary>
    /// <param name="str">要转换的字符串</param>
    /// <param name="allowNumber">是否允许解析数字形式的日期（如 Excel 序列号）</param>
    /// <returns>转换后的 DateTime?，如果无法转换则返回 null</returns>
    public static DateTime? ToDateTime(this string str, bool allowNumber = false)
    {
        if (str == null) return null;

        str = str.Trim();

        if (string.IsNullOrEmpty(str) || (str.Length < 8 && !allowNumber)) return null;

        // 保留小数点用于时间表示，移除其它非必要字符
        // 这里不再简单地将 "." 替换为 "-"，因为小数点在数字中有特殊含义
        // str = str.Replace(".", "-");

        // 判断是否包含 "-" 来识别是否为常规日期格式
        if (str.Contains("-", StringComparison.Ordinal))
        {
            switch (str.Length)
            {
                case 10:
                    // 格式: yyyy-MM-dd
                    if (DateTime.TryParseExact(str, "yyyy-MM-dd", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date10))
                    {
                        return date10;
                    }

                    break;

                case 16:
                    // 格式: yyyy-MM-dd HH:mm
                    if (DateTime.TryParseExact(str, "yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date16))
                    {
                        return date16;
                    }

                    break;

                case 19:
                    // 格式: yyyy-MM-dd HH:mm:ss
                    if (DateTime.TryParseExact(str, "yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date19))
                    {
                        return date19;
                    }

                    break;

                default:
                    // 尝试通用的日期时间转换
                    if (DateTime.TryParse(str, CultureInfo.CurrentCulture, DateTimeStyles.None, out var dateDefault))
                    {
                        return dateDefault;
                    }

                    break;
            }
        }
        else
        {
            switch (str.Length)
            {
                case 8:
                    // 格式: yyyyMMdd
                    if (DateTime.TryParseExact(str, "yyyyMMdd", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date8))
                    {
                        return date8;
                    }

                    break;

                case 14:
                    // 格式: yyyyMMddHHmmss
                    if (DateTime.TryParseExact(str, "yyyyMMddHHmmss", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date14))
                    {
                        return date14;
                    }

                    break;

                case 15:
                    // 格式: yyyyMMdd HHmmss
                    if (DateTime.TryParseExact(str, "yyyyMMdd HHmmss", CultureInfo.CurrentCulture, DateTimeStyles.None, out var date15))
                    {
                        return date15;
                    }

                    break;

                default:
                    if (allowNumber)
                    {
                        // 尝试将字符串解析为 double，以支持 Excel 序列号（包括小数部分）例如：45335.70659722222
                        if (double.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var serialDate))
                        {
                            // 调整基准日期为 1899-12-31，以匹配 Excel 的日期系统
                            var excelBaseDate = new DateTime(1899, 12, 31);

                            // 处理 Excel 1900 闰年错误（Excel 将 1900-02-29 视为合法日期）
                            // 如果 serialDate >= 60，需减去一天
                            if (serialDate >= 60)
                            {
                                serialDate -= 1;
                            }

                            try
                            {
                                var convertedDate = excelBaseDate.AddDays(serialDate);
                                return convertedDate;
                            }
                            catch
                            {
                                // 如果转换过程中出现异常（如日期超出范围），则返回 null
                                return null;
                            }
                        }
                    }

                    // 如果不允许数字形式，或者数字解析失败，尝试通用的日期时间转换
                    if (DateTime.TryParse(str, CultureInfo.CurrentCulture, DateTimeStyles.None, out var dateElse))
                    {
                        return dateElse;
                    }

                    break;
            }
        }

        // 如果所有解析方法都失败，则返回 null
        return null;
    }

    /// <summary>
    /// 将 string 数组转换成 ('1','2','3') 的形式，用于SQL的in运算
    /// </summary>
    /// <param name="strs"></param>
    /// <returns></returns>
    public static string ToInString(this IEnumerable<string> strs)
    {
        if (strs == null || !strs.Any()) return "('')";

        var rtn = "(";

        foreach (var str in strs)
        {
            if (rtn.Length > 1) rtn += ",";

            rtn += "'" + str + "'";
        }

        return rtn + ")";
    }

    /// <summary>
    /// 将 string 数组转换成 ('1','2','3') 的形式，用于SQL的in运算
    /// </summary>
    /// <param name="strs"></param>
    /// <returns></returns>
    public static string ToInString(this IEnumerable<Guid> strs)
    {
        if (strs == null || !strs.Any()) return "('')";

        var rtn = "(";

        foreach (var str in strs)
        {
            if (rtn.Length > 1) rtn += ",";

            rtn += "'" + str + "'";
        }

        return rtn + ")";
    }

    /// <summary>
    /// 将 int 数组转换成 (1,2,3) 的形式，用于SQL的in运算
    /// </summary>
    /// <param name="strs"></param>
    /// <returns></returns>
    public static string ToInString(this IEnumerable<int> strs)
    {
        if (strs == null || !strs.Any()) return "(null)";

        var rtn = "(";

        foreach (var str in strs)
        {
            if (rtn.Length > 1) rtn += ",";

            rtn += str.ToString();
        }

        return rtn + ")";
    }

    /// <summary>
    /// 将 long 数组转换成 (1,2,3) 的形式，用于SQL的in运算
    /// </summary>
    /// <param name="strs"></param>
    /// <returns></returns>
    public static string ToInString(this IEnumerable<long> strs)
    {
        if (strs == null || !strs.Any()) return "(null)";

        var rtn = "(";

        foreach (var str in strs)
        {
            if (rtn.Length > 1) rtn += ",";

            rtn += str.ToString();
        }

        return rtn + ")";
    }

    /// <summary>
    /// 编号+1
    /// </summary>
    /// <param name="numberStr"></param>
    /// <returns></returns>
    public static string Increase(this string numberStr)
    {
        if (numberStr == "") return "";

        var jw = true; //进位
        var charIndex = numberStr.Length - 1;
        var resultStr = "";

        while (charIndex >= 0)
        {
            if (jw == true)
            {
                jw = false;
                if (numberStr[charIndex] == '9' || numberStr[charIndex] == 'Z' || numberStr[charIndex] == 'z')
                {
                    resultStr = "0" + resultStr;
                    jw = true;
                }
                else
                {
                    var asciiValue = (int)numberStr[charIndex] + 1;
                    var ascii = (char)asciiValue;

                    resultStr = new string(ascii, 1) + resultStr;
                }
            }
            else
            {
                resultStr = new string(numberStr[charIndex], 1) + resultStr;
            }

            charIndex--;
        }

        return resultStr;
    }

    /// <summary>
    /// 编号+1，包含数字、字母
    /// </summary>
    /// <param name="number"></param>
    /// <returns></returns>
    public static string Increase2(this string number)
    {
        string[] chars = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l", "m", "n", "o", "p", "q", "r", "s", "t", "u", "v", "w", "x", "y", "z" };

        var index = Array.IndexOf(chars, number.Right(1));
        if (index == chars.Length - 1)
        {
            //如果是最后一位
            if (number.Length == 1)
            {
                //如果只有一位，返回0，从头开始循环
                return "0";
            }
            else
            {
                //否则，返回第一位，且前面的字符串进1
                return number.Left(number.Length - 1).Increase2() + chars[0];
            }
        }
        else
        {
            //否则，取下一个字符填充
            return number.Left(number.Length - 1) + chars[index + 1];
        }
    }

    //过滤方法
    public static string CleanInvalidFileName(this string fileName)
    {
        var invalidFileNameChars = new[] { '"', '<', '>', '|', '\0', '\u0001', '\u0002', '\u0003', '\u0004', '\u0005', '\u0006', '\a', '\b', '\t', '\n', '\v', '\f', '\r', '\u000e', '\u000f', '\u0010', '\u0011', '\u0012', '\u0013', '\u0014', '\u0015', '\u0016', '\u0017', '\u0018', '\u0019', '\u001a', '\u001b', '\u001c', '\u001d', '\u001e', '\u001f', ':', '*', '?', '\\', '/' };

        fileName = fileName + "";

        fileName = invalidFileNameChars.Aggregate(fileName, (current, c) => current.Replace(c + "", ""));

        if (fileName.Length > 1)
            if (fileName[0] == '.')
                fileName = "dot" + fileName.TrimStart('.');

        return fileName;
    }

    //填充到指定长度，添加到前面
    public static string Fill2LengthForHeader(this string source, string chars, int n)
    {
        if (source == null) source = "";

        for (var i = 0; i < n; i++)
        {
            source.Insert(source.Length, chars);
        }

        return source;
    }

    /// <summary>
    /// 填充到指定长度
    /// </summary>
    /// <param name="source"></param>
    /// <param name="newLength"></param>
    /// <param name="chars"></param>
    /// <returns></returns>
    public static string Fill2Length(this string source, int newLength, string chars = " ")
    {
        if (source == null) source = "";

        var len = System.Text.Encoding.Default.GetBytes(source).Length;

        for (var i = len; i < newLength; i++)
        {
            source += chars;
        }

        return source;
    }

    public static List<long> Split2LongList(this string str)
    {
        if (str.IsNullOrEmpty()) return new List<long>();

        var value = new List<long>();
        long num;

        var list = str.Split(',');

        foreach (var item in list)
        {
            try
            {
                long.TryParse(item, out num);

                value.Add(num);
            }
            catch (Exception)
            {
            }
        }

        return value;
    }

    public static List<int> Split2IntList(this string str)
    {
        if (str.IsNullOrEmpty()) return new List<int>();

        var value = new List<int>();
        int num;

        var list = str.Split(',');

        foreach (var item in list)
        {
            try
            {
                int.TryParse(item, out num);

                value.Add(num);
            }
            catch (Exception)
            {
            }
        }

        return value;
    }

    /// <summary>
    /// 移除起始字符串
    /// </summary>
    /// <param name="value">值</param>
    /// <param name="start">要移除的值</param>
    public static string RemoveStart(this string value, string start)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        if (string.IsNullOrEmpty(start))
            return value;
        if (value.StartsWith(start, StringComparison.Ordinal) == false)
            return value;
        return value.Substring(start.Length, value.Length - start.Length);
    }

    /// <summary>
    /// 移除起始字符串
    /// </summary>
    /// <param name="value">值</param>
    /// <param name="start">要移除的值</param>
    public static StringBuilder RemoveStart(this StringBuilder value, string start)
    {
        if (value == null || value.Length == 0)
            return null;
        if (string.IsNullOrEmpty(start))
            return value;
        if (start.Length > value.Length)
            return value;
        var chars = start.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (value[i] != chars[i])
                return value;
        }

        return value.Remove(0, start.Length);
    }

    /// <summary>
    /// 将PascalCase字符串分割为单词
    /// 例如: "ThisIsATest" -> "This Is A Test"
    /// </summary>
    /// <param name="value">需要分割的PascalCase字符串</param>
    /// <returns>分割后的字符串</returns>
    public static string SplitPascalCase(this string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        // 正则匹配：在大写字母前插入空格，但保持连续的大写字母在一起
        // 例如：XMLEditor -> XML Editor, AutomaticTrackingSystem -> Automatic Tracking System
        return Regex.Replace(
            value,
            "(?<=[A-Za-z])(?=[A-Z][a-z])|(?<=[^A-Z])(?=[A-Z])|(?<=[A-Za-z])(?=[^A-Za-z])",
            " "
        ).Trim();
    }
}
