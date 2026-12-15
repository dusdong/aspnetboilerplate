namespace Abp.Data.SelectList;

public class CheckboxGroupItem<T>
{
    public string Label { get; set; }

    public T Value { get; set; }

    public bool Checked { get; set; }

    public bool Disabled { get; set; }

    public CheckboxGroupItem()
    {
    }

    public CheckboxGroupItem(T value, string label)
    {
        Value = value;
        Label = label;
        Checked = false;
        Disabled = false;
    }
}