namespace Abp.Helpers;

public interface IConfigHelper
{
    /// <summary>
    /// 读取节点，并转换为POCO对象
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    T GetSection<T>(string key);

    /// <summary>
    /// 根据Key取Value值
    /// </summary>
    /// <param name="key"></param>
    string GetValue(string key);

    /// <summary>
    /// 根据key权的value值
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="key"></param>
    /// <returns></returns>
    T GetValue<T>(string key);

    /// <summary>
    /// 根据Key修改Value
    /// </summary>
    /// <param name="key">要修改的Key</param>
    /// <param name="value">要修改为的值</param>
    void SetValue(string key, string value);

    /// <summary>
    /// 添加新的Key ，Value键值对
    /// </summary>
    /// <param name="key">Key</param>
    /// <param name="value">Value</param>
    void Add(string key, string value);

    /// <summary>
    /// 根据Key删除项
    /// </summary>
    /// <param name="key">Key</param>
    void Remove(string key);
}
