using System;
using System.IO;
using Abp.Dependency;

namespace Abp.Helpers;

public class ImageHelper : IImageHelper, ITransientDependency
{

    public string GetMimeTypeFromFileName(string fileName)
    {
        var mimeType = "";

        var fileExtension = Path.GetExtension(fileName);
        if (!String.IsNullOrEmpty(fileExtension))
            fileExtension = fileExtension.ToLowerInvariant();

        switch (fileExtension)
        {
            case ".bmp":
                mimeType = "image/bmp";
                break;
            case ".gif":
                mimeType = "image/gif";
                break;
            case ".jpeg":
            case ".jpg":
            case ".jpe":
            case ".jfif":
            case ".pjpeg":
            case ".pjp":
                mimeType = "image/jpeg";
                break;
            case ".png":
                mimeType = "image/png";
                break;
            case ".tiff":
            case ".tif":
                mimeType = "image/tiff";
                break;
            default:
                break;
        }

        return mimeType;
    }

    /// <summary>
    /// Returns the file extension from mime type.
    /// </summary>
    /// <param name="mimeType">Mime type</param>
    /// <returns>File extension</returns>
    public virtual string GetFileExtensionFromMimeType(string mimeType)
    {
        if (mimeType == null)
            return null;

        //also see System.Web.MimeMapping for more mime types

        string[] parts = mimeType.Split('/');
        string lastPart = parts[parts.Length - 1];
        switch (lastPart)
        {
            case "pjpeg":
                lastPart = "jpg";
                break;
            case "x-png":
                lastPart = "png";
                break;
            case "x-icon":
                lastPart = "ico";
                break;
        }
        return lastPart;
    }

}