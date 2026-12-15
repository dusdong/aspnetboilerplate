using System.Collections.Generic;

namespace Abp.Data.Chart;

/// <summary>
/// 返回年度统计
/// </summary>
public class ChartItem
{
    public string Name { get; set; }

    public IEnumerable<decimal> Data { get; set; }
}

public class ChartData
{
    public IEnumerable<string> Categories { get; set; }

    public IEnumerable<ChartItem> Items { get; set; }
}


public class BarDataItem
{
    public string X { get; set; }

    public decimal Y { get; set; }
}