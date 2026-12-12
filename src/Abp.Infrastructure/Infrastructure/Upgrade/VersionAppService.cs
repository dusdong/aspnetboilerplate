using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Abp.UI;
using Newtonsoft.Json;

namespace Abp.Infrastructure.Upgrade
{
    public class VersionAppService : IVersionAppService
    {
        public IAbpFolders AbpFolders { get; set; }

        public List<AppVersion> GetList()
        {
            var filePath = Path.Combine(AbpFolders.UpgradeFolder, "version.json");

            //读取json文件
            using (StreamReader sr = new StreamReader(filePath))
            {
                try
                {
                    JsonSerializer serializer = new JsonSerializer();
                    //serializer.Converters.Add(new JavaScriptDateTimeConverter());
                    //serializer.NullValueHandling = NullValueHandling.Ignore;

                    //构建Json.net的读取流
                    JsonReader reader = new JsonTextReader(sr);
                    //对读取出的Json.net的reader流进行反序列化，并装载到模型中
                    var list = serializer.Deserialize<List<AppVersion>>(reader);

                    return list;
                }
                catch (Exception ex)
                {
                    throw new UserFriendlyException("读取version文件时出错，错误原因：{0}", ex.Message);
                }
            }
        }

        public AppUpdates CheckUpdates(string version)
        {
            var appUpdates = new AppUpdates();

            var versions = GetList();

            //查找该版本号是否存在
            var current = versions.SingleOrDefault(item => item.Version == version);
            if (current == null)
            {
                appUpdates.Successful = false;
                appUpdates.Message = string.Format("没有该版本号{0}", version);

                return appUpdates;
            }

            appUpdates.Successful = true;

            //取得版本号大于指定版本号的版本列列表
            appUpdates.UpdateVersions = versions.Where(ver => IsNewVersion(version, ver.Version));

            //是否有新版本
            appUpdates.IsAvailable = appUpdates.UpdateVersions.Any();

            if (appUpdates.IsAvailable)
            {
                appUpdates.LatestVersion = appUpdates.UpdateVersions.First().Version;
            }

            return appUpdates;
        }

        private bool IsNewVersion(string from, string to)
        {
            var fromVersion = from.Split('.');
            var toVersion = to.Split('.');

            if (fromVersion.Length != 3 || toVersion.Length != 3) return false;

            if (int.Parse(fromVersion[0]) < int.Parse(toVersion[0]) ||
                int.Parse(fromVersion[1]) < int.Parse(toVersion[1]) ||
                int.Parse(fromVersion[2]) < int.Parse(toVersion[2])) return true;

            return false;
        }
    }
}
