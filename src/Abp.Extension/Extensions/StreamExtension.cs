using System.IO;
using System.Threading.Tasks;

namespace Abp.Extensions;

public static class StreamExtension
{
    public static async Task<byte[]> ToBytesAsync(this Stream stream)
    {
        // 检查流是否支持查找
        if (stream.CanSeek)
        {
            // 将流的位置重置到开始
            stream.Position = 0;
        }

        using (var memoryStream = new MemoryStream())
        {
            // 异步复制流内容到内存流
            await stream.CopyToAsync(memoryStream);

            // 将内存流转换为字节数组
            return memoryStream.ToArray();
        }
    }
}