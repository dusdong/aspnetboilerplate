using System;
using System.Security.Cryptography;
using System.Text;

namespace Abp.Helpers;
/************************************************************
 * RSA 工具类：兼容 Java / PEM / XML 三种常见密钥格式，提供加密、解密、签名、验签能力。
 *
 * hashAlgorithm 支持：MD5、SHA1、SHA256、SHA384、SHA512。
 *
 * 兼容性约束：
 * 1. 加解密继续沿用 PKCS#1 v1.5 padding；
 * 2. 签名/验签继续沿用历史字符串算法名映射；
 * 3. 该类主要用于兼容既有接口，不主动切换到 OAEP / PSS。
 */

public abstract class RSAHelper
{
    // 这里继续保留 PKCS#1 v1.5 padding 与字符串算法名映射，目的是兼容历史 Java/PEM/XML 密钥和已有签名结果。
    #region  加密

    /// <summary>
    /// RSA加密
    /// </summary>
    /// <param name="publicKeyJava"></param>
    /// <param name="data"></param>
    /// <returns></returns>
    public static string EncryptJava(string publicKeyJava, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromPublicKeyJavaString(publicKeyJava);

        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Encrypt(Encoding.GetEncoding(encoding).GetBytes(data), RSAEncryptionPadding.Pkcs1);

        return Convert.ToBase64String(cipherbytes);
    }

    /// <summary>
    /// RSA加密
    /// </summary>
    /// <param name="publicKeyCSharp"></param>
    /// <param name="data"></param>
    /// <returns></returns>
    public static string EncryptCSharp(string publicKeyCSharp, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromXmlString(publicKeyCSharp);

        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Encrypt(Encoding.GetEncoding(encoding).GetBytes(data), RSAEncryptionPadding.Pkcs1);

        return Convert.ToBase64String(cipherbytes);
    }

    /// <summary>
    /// RSA加密PEM秘钥
    /// </summary>
    /// <param name="publicKeyPEM"></param>
    /// <param name="data"></param>
    /// <returns></returns>
    public static string EncryptPEM(string publicKeyPEM, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.LoadPublicKeyPEM(publicKeyPEM);

        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Encrypt(Encoding.GetEncoding(encoding).GetBytes(data), RSAEncryptionPadding.Pkcs1);

        return Convert.ToBase64String(cipherbytes);
    }

    #endregion

    #region 解密

    /// <summary>
    /// RSA解密
    /// </summary>
    /// <param name="privateKeyJava"></param>
    /// <param name="content"></param>
    /// <returns></returns>
    public static string DecryptJava(string privateKeyJava, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromPrivateKeyJavaString(privateKeyJava);
        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Decrypt(Convert.FromBase64String(data), RSAEncryptionPadding.Pkcs1);

        return Encoding.GetEncoding(encoding).GetString(cipherbytes);
    }

    /// <summary>
    /// RSA解密
    /// </summary>
    /// <param name="privateKeyCSharp"></param>
    /// <param name="content"></param>
    /// <returns></returns>
    public static string DecryptCSharp(string privateKeyCSharp, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromXmlString(privateKeyCSharp);
        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Decrypt(Convert.FromBase64String(data), RSAEncryptionPadding.Pkcs1);

        return Encoding.GetEncoding(encoding).GetString(cipherbytes);
    }

    /// <summary>
    /// RSA解密
    /// </summary>
    /// <param name="privateKeyPEM"></param>
    /// <param name="content"></param>
    /// <returns></returns>
    public static string DecryptPEM(string privateKeyPEM, string data, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.LoadPrivateKeyPEM(privateKeyPEM);
        // 为兼容历史对接结果，统一保留 PKCS#1 v1.5 填充。
        var cipherbytes = rsa.Decrypt(Convert.FromBase64String(data), RSAEncryptionPadding.Pkcs1);

        return Encoding.GetEncoding(encoding).GetString(cipherbytes);
    }

    #endregion


    #region 加签

    /// <summary>
    /// RSA签名
    /// </summary>
    /// <param name="privateKeyJava">私钥</param>
    /// <param name="data">待签名的内容</param>
    /// <returns></returns>
    public static string RSASignJava(string data, string privateKeyJava, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromPrivateKeyJavaString(privateKeyJava); //加载私钥

        // 旧接口以字符串方式传入哈希算法，这里统一映射到现代 RSA API。
        var dataBytes = Encoding.GetEncoding(encoding).GetBytes(data);
        var HashbyteSignature = rsa.SignData(dataBytes, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(HashbyteSignature);
    }

    /// <summary>
    /// RSA签名
    /// </summary>
    /// <param name="privateKeyPEM">私钥</param>
    /// <param name="data">待签名的内容</param>
    /// <returns></returns>
    public static string RSASignPEM(string data, string privateKeyPEM, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.LoadPrivateKeyPEM(privateKeyPEM); //加载私钥
        var dataBytes = Encoding.GetEncoding(encoding).GetBytes(data);
        var HashbyteSignature = rsa.SignData(dataBytes, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(HashbyteSignature);
    }

    /// <summary>
    /// RSA签名CSharp
    /// </summary>
    /// <param name="privateKeyCSharp">私钥</param>
    /// <param name="data">待签名的内容</param>
    /// <returns></returns>
    public static string RSASignCSharp(string data, string privateKeyCSharp, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromXmlString(privateKeyCSharp); //加载私钥
        var dataBytes = Encoding.GetEncoding(encoding).GetBytes(data);
        var HashbyteSignature = rsa.SignData(dataBytes, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(HashbyteSignature);
    }

    #endregion

    #region 验签

    /// <summary>
    /// 验证签名-方法一
    /// </summary>
    /// <param name="data"></param>
    /// <param name="signature"></param>
    /// <param name="encoding"></param>
    /// <returns></returns>
    public static bool VerifyJava(string data, string publicKeyJava, string signature, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        //导入公钥，准备验证签名
        rsa.FromPublicKeyJavaString(publicKeyJava);
        //返回数据验证结果
        byte[] Data = Encoding.GetEncoding(encoding).GetBytes(data);
        byte[] rgbSignature = Convert.FromBase64String(signature);

        return rsa.VerifyData(Data, rgbSignature, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);

        //return SignatureDeformatter(publicKeyJava, data, signature);

        //return CheckSign(publicKeyJava, data, signature);

        //return rsa.VerifyData(Encoding.GetEncoding(encoding).GetBytes(data), "MD5", Encoding.GetEncoding(encoding).GetBytes(signature));
    }

    /// <summary>
    /// 验证签名PEM
    /// </summary>
    /// <param name="data"></param>
    /// <param name="signature"></param>
    /// <param name="encoding"></param>
    /// <returns></returns>
    public static bool VerifyPEM(string data, string publicKeyPEM, string signature, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        //导入公钥，准备验证签名
        rsa.LoadPublicKeyPEM(publicKeyPEM);
        //返回数据验证结果
        byte[] Data = Encoding.GetEncoding(encoding).GetBytes(data);
        byte[] rgbSignature = Convert.FromBase64String(signature);

        return rsa.VerifyData(Data, rgbSignature, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
    }

    /// <summary>
    /// 验证签名CSharp
    /// </summary>
    /// <param name="data"></param>
    /// <param name="signature"></param>
    /// <param name="encoding"></param>
    /// <returns></returns>
    public static bool VerifyCSharp(string data, string publicKeyCSharp, string signature, string hashAlgorithm = "MD5", string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        //导入公钥，准备验证签名
        rsa.LoadPublicKeyPEM(publicKeyCSharp);
        //返回数据验证结果
        byte[] Data = Encoding.GetEncoding(encoding).GetBytes(data);
        byte[] rgbSignature = Convert.FromBase64String(signature);

        return rsa.VerifyData(Data, rgbSignature, GetHashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
    }

    #region 签名验证-方法二

    /// <summary>
    /// 签名验证
    /// </summary>
    /// <param name="publicKey">公钥</param>
    /// <param name="p_strHashbyteDeformatter">待验证的用户名</param>
    /// <param name="signature">注册码</param>
    /// <returns>签名是否符合</returns>
    public static bool SignatureDeformatter(string publicKey, string data, string signature, string hashAlgorithm = "MD5")
    {
        try
        {
            byte[] rgbHash = ConvertToRgbHash(data);
            using RSA rsa = RSA.Create();
            //导入公钥，准备验证签名
            rsa.FromPublicKeyJavaString(publicKey);

            RSAPKCS1SignatureDeformatter deformatter = new RSAPKCS1SignatureDeformatter(rsa);
            deformatter.SetHashAlgorithm("MD5");
            byte[] rgbSignature = Convert.FromBase64String(signature);
            if (deformatter.VerifySignature(rgbHash, rgbSignature))
            {
                return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 签名数据转化为RgbHash
    /// </summary>
    /// <param name="data"></param>
    /// <param name="encoding"></param>
    /// <returns></returns>
    public static byte[] ConvertToRgbHash(string data, string encoding = "UTF-8")
    {
        using (MD5 md5 = MD5.Create())
        {
            byte[] bytes_md5_in = Encoding.GetEncoding(encoding).GetBytes(data);
            return md5.ComputeHash(bytes_md5_in);
        }
    }

    #endregion

    #region 签名验证-方法三

    /// <summary>
    /// 验证签名
    /// </summary>
    /// <param name="data">原始数据</param>
    /// <param name="sign">签名</param>
    /// <returns></returns>
    public static bool CheckSign(string publicKey, string data, string sign, string encoding = "UTF-8")
    {
        using RSA rsa = RSA.Create();
        rsa.FromPublicKeyJavaString(publicKey);
        using MD5 md5 = MD5.Create();

        byte[] Data = Encoding.GetEncoding(encoding).GetBytes(data);
        byte[] rgbSignature = Convert.FromBase64String(sign);
        if (rsa.VerifyData(Data, rgbSignature, HashAlgorithmName.MD5, RSASignaturePadding.Pkcs1))
        {
            return true;
        }

        return false;
    }

    private static HashAlgorithmName GetHashAlgorithmName(string hashAlgorithm)
    {
        // 旧接口以字符串形式传入算法名；统一收口到现代 RSA.SignData/VerifyData 所需的 HashAlgorithmName。
        return hashAlgorithm?.ToUpperInvariant() switch
        {
            "MD5" => HashAlgorithmName.MD5,
            "SHA1" => HashAlgorithmName.SHA1,
            "SHA256" => HashAlgorithmName.SHA256,
            "SHA384" => HashAlgorithmName.SHA384,
            "SHA512" => HashAlgorithmName.SHA512,
            _ => throw new NotSupportedException($"不支持的哈希算法：{hashAlgorithm}")
        };
    }

    #endregion

    #endregion
}