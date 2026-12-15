namespace Abp.Data.SelectList;

public class TransferItem<T>
{
    public T Key { get; set; }

    public string Title { get; set; }

    public string Direction { get; set; }
}