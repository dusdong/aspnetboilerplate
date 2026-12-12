namespace Abp
{
    /// <summary>
    /// 仿照 IAppFolders 创建
    /// </summary>
    public interface IAbpFolders
    {
        /// <summary>
        /// app升级文件夹
        /// </summary>
        string UpgradeFolder { get; }
    }
}
