using System.Collections.Generic;

namespace Abp.Data.Chart;

/// <summary>
/// 目前用于堆叠区域图
/// https://www.echartsjs.com/examples/zh/editor.html?c=area-stack
/// </summary>
public class EChartData
{
    public List<string> Legend { get; set; }

    public List<string> XAxis { get; set; }

    public List<EChartSeriesItem> Series { get; set; }
}

public class EChartSeriesItem
{
    public string Name { get; set; }

    public List<decimal?> Data { get; set; }
}