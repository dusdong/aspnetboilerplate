namespace Abp.Data.Image;

/// <summary>
/// 用于 Abp.Utilities.Image
/// </summary>
public interface IImage<T>
{
    T Id { get; set; }

    string FileName { get; set; }

    string MimeType { get; set; }

    bool IsNew { get; set; }

    string GetFileId();

}