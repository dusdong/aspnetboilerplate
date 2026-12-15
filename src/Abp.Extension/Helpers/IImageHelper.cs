namespace Abp.Helpers;

public interface IImageHelper
{

    string GetMimeTypeFromFileName(string fileName);

    /// <summary>
    /// Returns the file extension from mime type.
    /// </summary>
    /// <param name="mimeType">Mime type</param>
    /// <returns>File extension</returns>
    string GetFileExtensionFromMimeType(string mimeType);

}