using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Abp.Data;

/// <summary>
/// 业务操作结果信息类，对操作结果进行封装。
/// 包含操作类型（<see cref="OperationResultType"/>）和可选的消息描述。
/// </summary>
public class OperationResult
{
    #region 属性

    /// <summary>
    /// 获取或设置 操作结果类型。
    /// </summary>
    public OperationResultType ResultType { get; set; }

    /// <summary>
    /// 获取或设置 操作返回信息（错误或提示信息）。
    /// </summary>
    public string Message { get; set; }

    #endregion

    #region 构造函数

    /// <summary>
    /// 使用默认值初始化实例（默认视为失败）。
    /// </summary>
    public OperationResult() : this(false)
    {
    }

    /// <summary>
    /// 根据布尔值初始化实例（true -> Success, false -> Error）。
    /// </summary>
    /// <param name="result">表示是否成功。</param>
    public OperationResult(bool result)
    {
        if (result)
            ResultType = OperationResultType.Success;
        else
            ResultType = OperationResultType.Error;
    }

    /// <summary>
    /// 使用消息初始化实例（默认为失败）。
    /// </summary>
    /// <param name="message">返回的消息。</param>
    public OperationResult(string message)
        : this(false)
    {
        Message = message;
    }

    /// <summary>
    /// 初始化一个带布尔结果与消息的实例。
    /// </summary>
    /// <param name="result">是否成功。</param>
    /// <param name="message">返回消息。</param>
    public OperationResult(bool result, string message)
        : this(result)
    {
        Message = message;
    }

    /// <summary>
    /// 使用指定的 <see cref="OperationResultType"/> 初始化实例。
    /// </summary>
    /// <param name="resultType">操作结果类型。</param>
    public OperationResult(OperationResultType resultType)
    {
        ResultType = resultType;
    }

    /// <summary>
    /// 使用指定的结果类型与消息初始化实例。
    /// </summary>
    /// <param name="resultType">操作结果类型。</param>
    /// <param name="message">返回消息。</param>
    public OperationResult(OperationResultType resultType, string message)
        : this(resultType)
    {
        Message = message;
    }

    #endregion

    #region 运算符操作

    /// <summary>
    /// 支持 if (operationResult) 的语义，null 安全。
    /// </summary>
    public static bool operator true(OperationResult param)
    {
        return param != null && param.ResultType == OperationResultType.Success;
    }

    /// <summary>
    /// 支持 if (!operationResult) 的语义，null 安全。
    /// </summary>
    public static bool operator false(OperationResult param)
    {
        return param == null || param.ResultType != OperationResultType.Success;
    }

    /// <summary>
    /// 逻辑非运算符，等价于 !(param?.IsSuccess ?? false) 的语义（基于 ResultType）。
    /// </summary>
    public static bool operator !(OperationResult param)
    {
        return param == null || param.ResultType != OperationResultType.Success;
    }

    /// <summary>
    /// 允许与 bool 比较（如 rd == true），对 null 做安全处理。
    /// </summary>
    public static bool operator ==(OperationResult arg1, bool arg2)
    {
        var left = arg1 != null && arg1.ResultType == OperationResultType.Success;
        return left == arg2;
    }

    /// <summary>
    /// 与 bool 的不等比较，null 安全。
    /// </summary>
    public static bool operator !=(OperationResult arg1, bool arg2)
    {
        var left = arg1 != null && arg1.ResultType == OperationResultType.Success;
        return left != arg2;
    }

    /// <summary>
    /// 隐式将 bool 转为 <see cref="OperationResult"/>（创建新实例）。
    /// 注意：此操作会分配新对象，若在热点频繁使用会带来额外分配。
    /// </summary>
    public static implicit operator OperationResult(bool arg)
    {
        return arg ? new OperationResult(OperationResultType.Success) : new OperationResult(OperationResultType.Error);
    }

    /// <summary>
    /// 隐式将 <see cref="OperationResult"/> 转为 bool，null 安全返回 false。
    /// </summary>
    public static implicit operator bool(OperationResult arg)
    {
        return arg != null && arg.ResultType == OperationResultType.Success;
    }

    #endregion

    #region 相等性覆写

    /// <summary>
    /// 判断另一个对象是否与本实例等价（比较 ResultType 与 Message）。
    /// </summary>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is null || obj.GetType() != this.GetType()) return false;

        var other = (OperationResult)obj;
        return this.ResultType == other.ResultType
               && string.Equals(this.Message, other.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// 生成哈希码；对 Message 进行 null-safe 处理，不会修改对象状态。
    /// </summary>
    public override int GetHashCode()
    {
        var msg = this.Message ?? string.Empty;
        unchecked
        {
            int hash = 17;
            hash = hash * 23 + ResultType.GetHashCode();
            hash = hash * 23 + msg.GetHashCode();
            return hash;
        }
    }

    #endregion
}

/// <summary>
/// 泛型的业务操作结果，包含附加返回数据 <typeparamref name="T"/>。
/// </summary>
/// <typeparam name="T">附加数据类型。</typeparam>
public class OperationResult<T>
{
    #region 属性

    /// <summary>
    /// 获取或设置 操作结果类型。
    /// </summary>
    public OperationResultType ResultType { get; set; }

    /// <summary>
    /// 获取或设置 操作返回信息。
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// 获取或设置 附加的返回数据（例如业务返回值）。
    /// </summary>
    public T AppendData { get; set; }

    #endregion

    #region 构造函数

    /// <summary>
    /// 默认构造，默认视为失败。
    /// </summary>
    public OperationResult() : this(false)
    {
    }

    /// <summary>
    /// 使用附加数据初始化，默认将 ResultType 置为 Success。
    /// </summary>
    /// <param name="appendData">附加的数据。</param>
    public OperationResult(T appendData)
    {
        ResultType = OperationResultType.Success;
        AppendData = appendData;
    }

    /// <summary>
    /// 使用布尔结果初始化（true -> Success, false -> Error）。
    /// </summary>
    /// <param name="result">是否成功。</param>
    public OperationResult(bool result)
    {
        ResultType = result ? OperationResultType.Success : OperationResultType.Error;
    }

    /// <summary>
    /// 使用消息初始化，默认失败。
    /// </summary>
    /// <param name="message">返回消息。</param>
    public OperationResult(string message)
        : this(false)
    {
        Message = message;
    }

    /// <summary>
    /// 使用布尔结果与消息初始化。
    /// </summary>
    public OperationResult(bool result, string message)
        : this(result)
    {
        Message = message;
    }

    /// <summary>
    /// 使用指定结果类型初始化。
    /// </summary>
    public OperationResult(OperationResultType resultType)
    {
        ResultType = resultType;
    }

    /// <summary>
    /// 使用指定结果类型与消息初始化。
    /// </summary>
    public OperationResult(OperationResultType resultType, string message)
        : this(resultType)
    {
        Message = message;
    }

    /// <summary>
    /// 使用结果类型、消息与附加数据初始化。
    /// </summary>
    public OperationResult(OperationResultType resultType, string message, T appendData)
        : this(resultType, message)
    {
        AppendData = appendData;
    }

    public OperationResult(bool result, string message, T appendData)
        : this(result, message)
    {
        AppendData = appendData;
    }

    #endregion

    #region 运算符操作

    /// <summary>
    /// 支持 if (operationResult) 的语义，null 安全。
    /// </summary>
    public static bool operator true(OperationResult<T> param)
    {
        return param != null && param.ResultType == OperationResultType.Success;
    }

    /// <summary>
    /// 支持 if (!operationResult) 的语义，null 安全。
    /// </summary>
    public static bool operator false(OperationResult<T> param)
    {
        return param == null || param.ResultType != OperationResultType.Success;
    }

    /// <summary>
    /// 逻辑非运算符，基于 ResultType。
    /// </summary>
    public static bool operator !(OperationResult<T> param)
    {
        return param == null || param.ResultType != OperationResultType.Success;
    }

    /// <summary>
    /// 与 bool 的比较运算符，null 安全。
    /// </summary>
    public static bool operator ==(OperationResult<T> arg1, bool arg2)
    {
        var left = arg1 != null && arg1.ResultType == OperationResultType.Success;
        return left == arg2;
    }

    /// <summary>
    /// 与 bool 的不等比较运算符，null 安全。
    /// </summary>
    public static bool operator !=(OperationResult<T> arg1, bool arg2)
    {
        var left = arg1 != null && arg1.ResultType == OperationResultType.Success;
        return left != arg2;
    }

    /// <summary>
    /// 隐式将 bool 转为 <see cref="OperationResult{T}"/>（创建新实例）。
    /// </summary>
    public static implicit operator OperationResult<T>(bool arg)
    {
        return arg ? new OperationResult<T>(OperationResultType.Success) : new OperationResult<T>(OperationResultType.Error);
    }

    /// <summary>
    /// 隐式将泛型 OperationResult 转为 bool，null 安全返回 false。
    /// </summary>
    public static implicit operator bool(OperationResult<T> arg)
    {
        return arg != null && arg.ResultType == OperationResultType.Success;
    }

    #endregion

    #region 相等性覆写

    /// <summary>
    /// 判断另一个对象是否与本实例等价：比较 ResultType、Message 与 AppendData（使用 EqualityComparer{T}.Default）。
    /// </summary>
    public override bool Equals(object obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is null || obj.GetType() != this.GetType()) return false;

        var other = (OperationResult<T>)obj;
        var dataEqual = EqualityComparer<T>.Default.Equals(this.AppendData, other.AppendData);

        return this.ResultType == other.ResultType
               && string.Equals(this.Message, other.Message, StringComparison.Ordinal)
               && dataEqual;
    }

    /// <summary>
    /// 生成哈希码，包含 AppendData 的哈希（若为 null 则使用 0）。
    /// </summary>
    public override int GetHashCode()
    {
        var msg = this.Message ?? string.Empty;
        var dataHash = this.AppendData != null ? EqualityComparer<T>.Default.GetHashCode(this.AppendData) : 0;
        unchecked
        {
            int hash = 17;
            hash = hash * 23 + ResultType.GetHashCode();
            hash = hash * 23 + msg.GetHashCode();
            hash = hash * 23 + dataHash;
            return hash;
        }
    }

    #endregion
}

#region OperationResultType

/// <summary>
///     表示业务操作结果的枚举
/// </summary>
[Description("业务操作结果的枚举")]
public enum OperationResultType
{
    /// <summary>
    ///     操作成功
    /// </summary>
    [Description("操作成功。")]
    Success,

    /// <summary>
    ///     操作取消或操作没引发任何变化
    /// </summary>
    [Description("操作没有引发任何变化，提交取消。")]
    NoChanged,

    /// <summary>
    ///     参数错误
    /// </summary>
    [Description("参数错误。")]
    ParamError,

    /// <summary>
    ///     指定参数的数据不存在
    /// </summary>
    [Description("指定参数的数据不存在。")]
    QueryNull,

    /// <summary>
    ///     权限不足
    /// </summary>
    [Description("当前用户权限不足，不能继续操作。")]
    PurviewLack,

    /// <summary>
    ///     非法操作
    /// </summary>
    [Description("非法操作。")]
    IllegalOperation,

    /// <summary>
    ///     警告
    /// </summary>
    [Description("警告")]
    Warning,

    /// <summary>
    ///     操作引发错误
    /// </summary>
    [Description("操作引发错误。")]
    Error,
}

#endregion
