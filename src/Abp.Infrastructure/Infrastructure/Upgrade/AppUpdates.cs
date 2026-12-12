using System.Collections.Generic;

namespace Abp.Infrastructure.Upgrade
{
    public class AppUpdates
    {
        public bool Successful { get; set; }

        public bool IsAvailable { get; set; }

        public string LatestVersion { get; set; }

        public IEnumerable<AppVersion> UpdateVersions { get; set; }

        public string Message { get; set; }

    }
}
