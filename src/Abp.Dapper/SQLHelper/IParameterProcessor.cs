using System.Collections.Generic;

namespace Abp.SQLHelper
{
    /// <summary>
    /// 参数处理接口，用于统一处理SQL参数
    /// </summary>
    public interface IParameterProcessor
    {
        /// <summary>
        /// 处理SQL语句中的参数，将参数替换为对应的参数名
        /// </summary>
        /// <param name="sql">原始SQL语句</param>
        /// <param name="parameters">参数值数组</param>
        /// <param name="parameterCollection">最终参数集合</param>
        /// <returns>处理后的SQL语句</returns>
        string ProcessParameters(string sql, object[] parameters, ICollection<object> parameterCollection);

        /// <summary>
        /// 获取参数名称
        /// </summary>
        /// <param name="index">参数索引</param>
        /// <returns>参数名称</returns>
        string GetParameterName(int index);

        /// <summary>
        /// 处理复杂类型参数
        /// </summary>
        /// <param name="value">参数值</param>
        /// <param name="parameterCollection">参数集合</param>
        /// <returns>处理后的参数表达式</returns>
        string ProcessComplexParameter(object value, ICollection<object> parameterCollection);

        /// <summary>
        /// 处理对象参数，提取属性名和值
        /// </summary>
        /// <param name="parameters">参数对象</param>
        /// <returns>参数字典</returns>
        Dictionary<string, object> ProcessParameters(object parameters);
    }
}
