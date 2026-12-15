using DapperExtensions.Mapper;

namespace DapperExtensions
{
    /// <summary>
    /// 在生成 SQL 之前，按需动态解析最终表名。
    /// 可根据运行时上下文（如租户/年度）修改表名。
    /// 返回未加引号的表名（Schema 与引号由方言负责）。
    /// </summary>
    public interface ITableNameResolver
    {
        /// <param name="schemaName">映射的架构名（可能为空）</param>
        /// <param name="tableName">来自 ClassMapper 的原始表名</param>
        /// <param name="map">实体的完整映射信息，便于做更复杂的判断</param>
        /// <returns>解析后的（未加引号的）表名</returns>
        string Resolve(string schemaName, string tableName, IClassMapper map);
    }
}
