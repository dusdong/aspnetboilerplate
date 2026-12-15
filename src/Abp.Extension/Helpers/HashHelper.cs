using System;
using System.Linq;

namespace Abp.Helpers;

public class HashHelper
{
    /// <summary>
    /// 计算32位MD5码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_MD5_32(string word, bool toUpper = true)
    {
        try
        {
            using var md5 = System.Security.Cryptography.MD5.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = md5.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为MD5码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算16位MD5码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_MD5_16(string word, bool toUpper = true)
    {
        try
        {
            string sHash = Hash_MD5_32(word).Substring(8, 16);
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算32位2重MD5码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_2_MD5_32(string word, bool toUpper = true)
    {
        try
        {
            using var md5 = System.Security.Cryptography.MD5.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = md5.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为MD5码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            bytValue = System.Text.Encoding.UTF8.GetBytes(sHash);
            bytHash = md5.ComputeHash(bytValue);
            sHash = "";

            //根据计算得到的Hash码翻译为MD5码
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算16位2重MD5码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_2_MD5_16(string word, bool toUpper = true)
    {
        try
        {
            using var md5 = System.Security.Cryptography.MD5.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = md5.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为MD5码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            sHash = sHash.Substring(8, 16);

            bytValue = System.Text.Encoding.UTF8.GetBytes(sHash);
            bytHash = md5.ComputeHash(bytValue);
            sHash = "";

            //根据计算得到的Hash码翻译为MD5码
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            sHash = sHash.Substring(8, 16);

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算SHA-1码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_SHA_1(string word, bool toUpper = true)
    {
        try
        {
            using var sha1 = System.Security.Cryptography.SHA1.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = sha1.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为SHA-1码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算SHA-256码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_SHA_256(string word, bool toUpper = true)
    {
        try
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = sha256.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为SHA-1码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算SHA-384码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_SHA_384(string word, bool toUpper = true)
    {
        try
        {
            using var sha384 = System.Security.Cryptography.SHA384.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = sha384.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为SHA-1码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }

    /// <summary>
    /// 计算SHA-512码
    /// </summary>
    /// <param name="word">字符串</param>
    /// <param name="toUpper">返回哈希值格式 true：英文大写，false：英文小写</param>
    /// <returns></returns>
    public static string Hash_SHA_512(string word, bool toUpper = true)
    {
        try
        {
            using var sha512 = System.Security.Cryptography.SHA512.Create();

            byte[] bytValue = System.Text.Encoding.UTF8.GetBytes(word);
            byte[] bytHash = sha512.ComputeHash(bytValue);

            //根据计算得到的Hash码翻译为SHA-1码
            string sHash = "", sTemp = "";
            for (int counter = 0; counter < bytHash.Count(); counter++)
            {
                long i = bytHash[counter] / 16;
                if (i > 9)
                {
                    sTemp = ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp = ((char)(i + 0x30)).ToString();
                }
                i = bytHash[counter] % 16;
                if (i > 9)
                {
                    sTemp += ((char)(i - 10 + 0x41)).ToString();
                }
                else
                {
                    sTemp += ((char)(i + 0x30)).ToString();
                }
                sHash += sTemp;
            }

            //根据大小写规则决定返回的字符串
            return toUpper ? sHash : sHash.ToLower();
        }
        catch (Exception ex)
        {
            throw new Exception(ex.Message);
        }
    }


}