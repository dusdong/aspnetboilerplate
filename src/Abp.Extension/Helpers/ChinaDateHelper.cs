using System;
using System.Collections;
using System.Globalization;
using Abp.Dependency;

namespace Abp.Helpers;

public class ChinaDateHelper : IChinaDateHelper, ITransientDependency
{
    private readonly ChineseLunisolarCalendar _china;
    private Hashtable _gHoliday;
    private Hashtable _nHoliday;
    private string[] JQ = { "小寒", "大寒", "立春", "雨水", "惊蛰", "春分", "清明", "谷雨", "立夏", "小满", "芒种", "夏至", "小暑", "大暑", "立秋", "处暑", "白露", "秋分", "寒露", "霜降", "立冬", "小雪", "大雪", "冬至" };
    private int[] JQData = { 0, 21208, 43467, 63836, 85337, 107014, 128867, 150921, 173149, 195551, 218072, 240693, 263343, 285989, 308563, 331033, 353350, 375494, 397447, 419210, 440795, 462224, 483532, 504758 };

    public ChinaDateHelper()
    {
        _china = new ChineseLunisolarCalendar();
        _gHoliday = new Hashtable();
        _nHoliday = new Hashtable();

        //公历节日
        _gHoliday.Add("0101", "元旦");
        _gHoliday.Add("0214", "情人节");
        _gHoliday.Add("0305", "雷锋日");
        _gHoliday.Add("0308", "妇女节");
        _gHoliday.Add("0312", "植树节");
        _gHoliday.Add("0315", "消费者权益日");
        _gHoliday.Add("0401", "愚人节");
        _gHoliday.Add("0501", "劳动节");
        _gHoliday.Add("0504", "青年节");
        _gHoliday.Add("0601", "儿童节");
        _gHoliday.Add("0701", "建党节");
        _gHoliday.Add("0801", "建军节");
        _gHoliday.Add("0910", "教师节");
        _gHoliday.Add("1001", "国庆节");
        _gHoliday.Add("1224", "平安夜");
        _gHoliday.Add("1225", "圣诞节");

        //农历节日
        _nHoliday.Add("0101", "春节");
        _nHoliday.Add("0115", "元宵节");
        _nHoliday.Add("0505", "端午节");
        _nHoliday.Add("0815", "中秋节");
        _nHoliday.Add("0909", "重阳节");
        _nHoliday.Add("1208", "腊八节");
    }

    public bool ValidateDate(DateTime dt)
    {
        return !(dt > _china.MaxSupportedDateTime || dt < _china.MinSupportedDateTime);
    }

    /// <summary>
    /// 获取农历
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetChinaDate(DateTime dt)
    {
        if (dt > _china.MaxSupportedDateTime || dt < _china.MinSupportedDateTime)
        {
            //日期范围：1901 年 2 月 19 日 - 2101 年 1 月 28 日
            throw new Exception(string.Format("日期超出范围！必须在{0}到{1}之间！", _china.MinSupportedDateTime.ToString("yyyy-MM-dd"), _china.MaxSupportedDateTime.ToString("yyyy-MM-dd")));
        }
        string str = string.Format("{0} {1}{2}", GetYear(dt), GetMonth(dt), GetDay(dt));
        string strJQ = GetSolarTerm(dt);
        if (strJQ != "")
        {
            str += " (" + strJQ + ")";
        }
        string strHoliday = GetHoliday(dt);
        if (strHoliday != "")
        {
            str += " " + strHoliday;
        }
        string strChinaHoliday = GetChinaHoliday(dt);
        if (strChinaHoliday != "")
        {
            str += " " + strChinaHoliday;
        }

        return str;
    }

    /// <summary>
    /// 获取农历年份
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetYear(DateTime dt)
    {
        int yearIndex = _china.GetSexagenaryYear(dt);
        string yearTG = " 甲乙丙丁戊己庚辛壬癸";
        string yearDZ = " 子丑寅卯辰巳午未申酉戌亥";
        string yearSX = " 鼠牛虎兔龙蛇马羊猴鸡狗猪";
        int year = _china.GetYear(dt);
        int yTG = _china.GetCelestialStem(yearIndex);
        int yDZ = _china.GetTerrestrialBranch(yearIndex);

        string str = string.Format("[{1}]{2}{3}{0}", year, yearSX[yDZ], yearTG[yTG], yearDZ[yDZ]);
        return str;
    }

    /// <summary>
    /// 获取农历月份
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetMonth(DateTime dt)
    {
        int year = _china.GetYear(dt);
        int iMonth = _china.GetMonth(dt);
        int leapMonth = _china.GetLeapMonth(year);
        bool isLeapMonth = iMonth == leapMonth;
        if (leapMonth != 0 && iMonth >= leapMonth)
        {
            iMonth--;
        }

        string szText = "正二三四五六七八九十";
        string strMonth = isLeapMonth ? "闰" : "";
        if (iMonth <= 10)
        {
            strMonth += szText.Substring(iMonth - 1, 1);
        }
        else if (iMonth == 11)
        {
            strMonth += "十一";
        }
        else
        {
            strMonth += "腊";
        }
        return strMonth + "月";
    }

    /// <summary>
    /// 获取农历日期
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetDay(DateTime dt)
    {
        int iDay = _china.GetDayOfMonth(dt);
        string szText1 = "初十廿三";
        string szText2 = "一二三四五六七八九十";
        string strDay;
        if (iDay == 20)
        {
            strDay = "二十";
        }
        else if (iDay == 30)
        {
            strDay = "三十";
        }
        else
        {
            strDay = szText1.Substring((iDay - 1) / 10, 1);
            strDay = strDay + szText2.Substring((iDay - 1) % 10, 1);
        }
        return strDay;
    }

    /// <summary>
    /// 获取节气
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetSolarTerm(DateTime dt)
    {
        DateTime dtBase = new DateTime(1900, 1, 6, 2, 5, 0);
        DateTime dtNew;
        double num;
        int y;
        string strReturn = "";

        y = dt.Year;
        for (int i = 1; i <= 24; i++)
        {
            num = 525948.76 * (y - 1900) + JQData[i - 1];
            dtNew = dtBase.AddMinutes(num);
            if (dtNew.DayOfYear == dt.DayOfYear)
            {
                strReturn = JQ[i - 1];
            }
        }

        return strReturn;
    }

    /// <summary>
    /// 获取公历节日
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetHoliday(DateTime dt)
    {
        string strReturn = "";
        object g = _gHoliday[dt.Month.ToString("00") + dt.Day.ToString("00")];
        if (g != null)
        {
            strReturn = g.ToString();
        }

        return strReturn;
    }

    /// <summary>
    /// 获取农历节日
    /// </summary>
    /// <param name="dt"></param>
    /// <returns></returns>
    public string GetChinaHoliday(DateTime dt)
    {
        string strReturn = "";
        int year = _china.GetYear(dt);
        int iMonth = _china.GetMonth(dt);
        int leapMonth = _china.GetLeapMonth(year);
        int iDay = _china.GetDayOfMonth(dt);
        if (_china.GetDayOfYear(dt) == _china.GetDaysInYear(year))
        {
            strReturn = "除夕";
        }
        else if (leapMonth != iMonth)
        {
            if (leapMonth != 0 && iMonth >= leapMonth)
            {
                iMonth--;
            }
            object n = _nHoliday[iMonth.ToString("00") + iDay.ToString("00")];
            if (n != null)
            {
                if (strReturn == "")
                {
                    strReturn = n.ToString();
                }
                else
                {
                    strReturn += " " + n.ToString();
                }
            }
        }

        return strReturn;
    }
}