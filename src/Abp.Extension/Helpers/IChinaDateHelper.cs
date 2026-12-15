using System;

namespace Abp.Helpers;

public interface IChinaDateHelper
{

    bool ValidateDate(DateTime dt);

    /// <summary>
    /// 获取农历
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetChinaDate(DateTime dt);

    /// <summary>
    /// 获取农历年份
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetYear(DateTime dt);

    /// <summary>
    /// 获取农历月份
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetMonth(DateTime dt);

    /// <summary>
    /// 获取农历日期
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetDay(DateTime dt);

    /// <summary>
    /// 获取节气
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetSolarTerm(DateTime dt);

    /// <summary>
    /// 获取公历节日
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetHoliday(DateTime dt);

    /// <summary>
    /// 获取农历节日
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    string GetChinaHoliday(DateTime dt);

}