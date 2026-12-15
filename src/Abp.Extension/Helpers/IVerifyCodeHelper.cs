namespace Abp.Helpers;

public interface IVerifyCodeHelper
{
    /// <summary>
    /// 生成随机数字
    /// </summary>
    /// <param name="length">生成长度</param>
    string Number(int length);

    /// <summary>
    /// 生成随机数字
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    string Number(int length, bool sleep);

    /// <summary>
    /// 生成随机字母与数字
    /// </summary>
    /// <param name="length">生成长度</param>
    string Str(int length);

    /// <summary>
    /// 生成随机字母与数字
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    string Str(int length, bool sleep);

    /// <summary>
    /// 生成随机纯字母随机数
    /// </summary>
    /// <param name="length">生成长度</param>
    string Str_char(int length);

    /// <summary>
    /// 生成随机纯字母随机数
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    string Str_char(int length, bool sleep);
}