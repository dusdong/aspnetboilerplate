using System;

namespace Abp.Infrastructure.Upgrade
{
    public class AppVersion
    {
        public string Version { get; set; }

        public string PublishDate { get; set; }

        public string[] Describe { get; set; }
    }
}
