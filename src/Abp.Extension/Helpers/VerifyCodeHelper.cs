using System;
using Abp.Dependency;

namespace Abp.Helpers;

/// <summary>
/// 验证码类
/// </summary>
public class VerifyCodeHelper : IVerifyCodeHelper, ITransientDependency
{
    #region 生成随机数字

    /// <summary>
    /// 生成随机数字
    /// </summary>
    /// <param name="length">生成长度</param>
    public string Number(int length)
    {
        return Number(length, false);
    }

    /// <summary>
    /// 生成随机数字
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    public string Number(int length, bool sleep)
    {
        if (sleep) System.Threading.Thread.Sleep(3);
        var result = "";

        //指定一个int型参数作为随机种子
        var random = new Random(GetRandomSeed());

        for (var i = 0; i < length; i++)
        {
            result += random.Next(10).ToString();
        }

        return result;
    }

    #endregion

    #region 生成随机字母与数字

    /// <summary>
    /// 生成随机字母与数字
    /// </summary>
    /// <param name="length">生成长度</param>
    public string Str(int length)
    {
        return Str(length, false);
    }

    /// <summary>
    /// 生成随机字母与数字
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    public string Str(int length, bool sleep)
    {
        if (sleep) System.Threading.Thread.Sleep(3);
        var pattern = new char[] {'0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z'};
        var result = "";
        var n = pattern.Length;
        var random = new Random(GetRandomSeed());

        for (var i = 0; i < length; i++)
        {
            var rnd = random.Next(0, n);
            result += pattern[rnd];
        }

        return result;
    }

    #endregion

    #region 生成随机纯字母随机数

    /// <summary>
    /// 生成随机纯字母随机数
    /// </summary>
    /// <param name="length">生成长度</param>
    public string Str_char(int length)
    {
        return Str_char(length, false);
    }

    /// <summary>
    /// 生成随机纯字母随机数
    /// </summary>
    /// <param name="length">生成长度</param>
    /// <param name="sleep">是否要在生成前将当前线程阻止以避免重复</param>
    public string Str_char(int length, bool sleep)
    {
        if (sleep) System.Threading.Thread.Sleep(3);
        var pattern = new char[] {'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z'};
        var result = "";
        var n = pattern.Length;
        var random = new Random(GetRandomSeed());

        for (var i = 0; i < length; i++)
        {
            var rnd = random.Next(0, n);
            result += pattern[rnd];
        }

        return result;
    }

    #endregion

    /// <summary>
    /// 获取随机种子
    /// </summary>
    /// <returns></returns>
    private int GetRandomSeed()
    {
        var bytes = new byte[4];

        System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);

        return BitConverter.ToInt32(bytes, 0);
    }
}