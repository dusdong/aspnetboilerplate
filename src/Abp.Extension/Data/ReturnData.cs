using System.Collections.Generic;

namespace Abp.Data;

/// <summary>
/// 表示一个通用的返回结果对象，包含操作是否成功、状态码和消息等信息。
/// 设计用于方法返回简单的执行状态，支持与 bool 的隐式转换与逻辑判断运算符（已做 null 安全）。
/// </summary>
public class ReturnData
{
    /// <summary>
    /// 获取或设置 操作是否成功。
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// 获取或设置 状态码（可用于业务错误码）。
    /// </summary>
    public int Code { get; set; }

    /// <summary>
    /// 获取或设置 返回消息或错误描述。
    /// </summary>
    public string Message { get; set; }


    /// <summary>
    /// 初始化一个默认的 <see cref="ReturnData"/> 实例，默认 IsSuccess 为 false。
    /// </summary>
    public ReturnData()
    {
    }

    /// <summary>
    /// 初始化一个指定成功状态的 <see cref="ReturnData"/> 实例。
    /// </summary>
    /// <param name="isSuccess">操作是否成功。</param>
    public ReturnData(bool isSuccess)
    {
        IsSuccess = isSuccess;
    }

    /// <summary>
    /// 初始化一个带消息的 <see cref="ReturnData"/> 实例。
    /// </summary>
    /// <param name="isSuccess">操作是否成功。</param>
    /// <param name="message">返回的消息或错误描述。</param>
    public ReturnData(bool isSuccess, string message)
    {
        IsSuccess = isSuccess;
        Message = message;
    }

    #region 运算符操作

    /// <summary>
    /// 支持直接在 if 判断中使用：if (returnData) 等价于 returnData != null && returnData.IsSuccess。
    /// </summary>
    public static bool operator true(ReturnData param) => param != null && param.IsSuccess;

    /// <summary>
    /// 支持直接在 if 判断中使用的 false 分支，已包含 null 安全。
    /// </summary>
    public static bool operator false(ReturnData param) => param == null || !param.IsSuccess;

    /// <summary>
    /// 逻辑非运算符，等价于 !(param?.IsSuccess ?? false)。
    /// </summary>
    public static bool operator !(ReturnData param) => !(param?.IsSuccess ?? false);

    /// <summary>
    /// 与 bool 的比较运算符：允许直接比较 <see cref="ReturnData"/> 与 bool，例如 (rd == true)。
    /// 对 null 值安全处理。
    /// </summary>
    public static bool operator ==(ReturnData arg1, bool arg2)
    {
        return (arg1?.IsSuccess ?? false) == arg2;
    }

    /// <summary>
    /// 与 bool 的不等比较运算符。
    /// </summary>
    public static bool operator !=(ReturnData arg1, bool arg2)
    {
        return (arg1?.IsSuccess ?? false) != arg2;
    }

    /// <summary>
    /// 隐式将 bool 转为 <see cref="ReturnData"/>（创建新实例）。
    /// 注意：这是便捷工厂，会分配新对象，若在热点频繁使用会带来额外分配。
    /// </summary>
    public static implicit operator ReturnData(bool arg)
    {
        return new ReturnData(arg);
    }

    /// <summary>
    /// 隐式将 <see cref="ReturnData"/> 转为 bool，null 安全返回 false。
    /// </summary>
    public static implicit operator bool(ReturnData arg)
    {
        return arg?.IsSuccess ?? false;
    }

    #endregion

    #region 相等性覆写

    /// <summary>
    /// 判断与另一个对象是否等价：比较 <see cref="IsSuccess"/>、<see cref="Code"/> 和 <see cref="Message"/>。
    /// </summary>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is null || obj.GetType() != this.GetType()) return false;

        var other = (ReturnData)obj;
        return this.IsSuccess == other.IsSuccess
               && this.Code == other.Code
               && string.Equals(this.Message, other.Message, System.StringComparison.Ordinal);
    }

    /// <summary>
    /// 生成哈希码；不会修改对象状态（例如不会把 null Message 置为空字符串）。
    /// 使用 unchecked 与常见乘数组合以减少冲突。
    /// </summary>
    public override int GetHashCode()
    {
        var msg = this.Message ?? string.Empty;
        unchecked
        {
            int hash = 17;
            hash = hash * 23 + IsSuccess.GetHashCode();
            hash = hash * 23 + Code.GetHashCode();
            hash = hash * 23 + msg.GetHashCode();
            return hash;
        }
    }

    #endregion
}

/// <summary>
/// 泛型的返回结果类型，可携带额外的返回数据 <typeparamref name="T"/>。
/// Equals/GetHashCode 已包含对 Data 的比较与哈希（使用 <see cref="EqualityComparer{T}.Default"/>）。
/// </summary>
/// <typeparam name="T">附加数据的类型。</typeparam>
public class ReturnData<T> : ReturnData
{
    /// <summary>
    /// 获取或设置 附加的数据（成功时通常包含业务返回值）。
    /// </summary>
    public T Data { get; set; }


    /// <summary>
    /// 初始化一个默认的泛型 <see cref="ReturnData{T}"/> 实例。
    /// </summary>
    public ReturnData()
    {
    }

    /// <summary>
    /// 初始化一个指定成功状态的泛型实例。
    /// </summary>
    /// <param name="isSuccess">是否成功。</param>
    public ReturnData(bool isSuccess)
    {
        IsSuccess = isSuccess;
    }

    /// <summary>
    /// 初始化一个带消息的泛型实例。
    /// </summary>
    /// <param name="isSuccess">是否成功。</param>
    /// <param name="message">返回消息。</param>
    public ReturnData(bool isSuccess, string message)
    {
        IsSuccess = isSuccess;
        Message = message;
    }

    /// <summary>
    /// 初始化一个带数据的泛型实例。
    /// </summary>
    /// <param name="isSuccess">是否成功。</param>
    /// <param name="data">返回数据。</param>
    public ReturnData(bool isSuccess, T data)
    {
        IsSuccess = isSuccess;
        Data = data;
    }

    /// <summary>
    /// 初始化并设置 Data，默认 IsSuccess 为 true。
    /// </summary>
    /// <param name="data">返回数据。</param>
    public ReturnData(T data)
    {
        IsSuccess = true;
        Data = data;
    }

    #region 运算符操作

    /// <summary>
    /// 支持 if (returnData) 的语义，null 安全。
    /// </summary>
    public static bool operator true(ReturnData<T> param) => param != null && param.IsSuccess;

    /// <summary>
    /// 支持 if (!returnData) 的语义，null 安全。
    /// </summary>
    public static bool operator false(ReturnData<T> param) => param == null || !param.IsSuccess;

    /// <summary>
    /// 逻辑非运算符。
    /// </summary>
    public static bool operator !(ReturnData<T> param) => !(param?.IsSuccess ?? false);

    /// <summary>
    /// 与 bool 的比较运算符，null 安全。
    /// </summary>
    public static bool operator ==(ReturnData<T> arg1, bool arg2)
    {
        return (arg1?.IsSuccess ?? false) == arg2;
    }

    /// <summary>
    /// 与 bool 的不等比较运算符，null 安全。
    /// </summary>
    public static bool operator !=(ReturnData<T> arg1, bool arg2)
    {
        return (arg1?.IsSuccess ?? false) != arg2;
    }

    /// <summary>
    /// 隐式将 bool 转为 <see cref="ReturnData{T}"/>（创建新实例）。
    /// </summary>
    public static implicit operator ReturnData<T>(bool arg)
    {
        return new ReturnData<T>(arg);
    }

    /// <summary>
    /// 隐式将泛型返回类型转为 bool，null 安全。
    /// </summary>
    public static implicit operator bool(ReturnData<T> arg)
    {
        return arg?.IsSuccess ?? false;
    }

    #endregion

    #region 相等性覆写

    /// <summary>
    /// 判断两个泛型返回对象是否相等：比较基类字段与 Data（使用 EqualityComparer{T}.Default）。
    /// </summary>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is null || obj.GetType() != this.GetType()) return false;

        var other = (ReturnData<T>)obj;
        var dataEqual = EqualityComparer<T>.Default.Equals(this.Data, other.Data);

        return this.IsSuccess == other.IsSuccess
               && this.Code == other.Code
               && string.Equals(this.Message, other.Message, System.StringComparison.Ordinal)
               && dataEqual;
    }

    /// <summary>
    /// 生成哈希码，包含 Data 的哈希（若 Data 为 null 则使用 0）。
    /// </summary>
    public override int GetHashCode()
    {
        var msg = this.Message ?? string.Empty;
        var dataHash = this.Data != null ? EqualityComparer<T>.Default.GetHashCode(this.Data) : 0;
        unchecked
        {
            int hash = 17;
            hash = hash * 23 + IsSuccess.GetHashCode();
            hash = hash * 23 + Code.GetHashCode();
            hash = hash * 23 + msg.GetHashCode();
            hash = hash * 23 + dataHash;
            return hash;
        }
    }

    #endregion
}
