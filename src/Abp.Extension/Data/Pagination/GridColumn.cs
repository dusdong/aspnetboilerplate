namespace Abp.Data.Pagination;

public class GridColumn
{
    public string Field { get; set; }

    public string Title { get; set; }

    public int Width { get; set; }

    public string Class { get; set; }

    public string Format { get; set; }

    public string FooterType { get; set; }

    public GridColumn()
    {
    }

    public GridColumn(string field, string title)
    {
        this.Field = field;
        this.Title = title;
    }
}