using Abp.Domain.Entities;
using SqlSugar;

namespace Abp.Infrastructure.Settings
{
    /// <summary>
    /// Represents a setting
    /// </summary>
    [SugarTable("Setting")]
    public class Setting : Entity, IMayHaveTenant
    {
        public Setting()
        {
        }

        public Setting(string name, string value, int storeId = 0, string storeName = "")
        {
            this.Name = name;
            this.Value = value;
            this.StoreId = storeId;
            this.StoreName = storeName;
        }

        /// <summary>
        /// Gets or sets the name
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the value
        /// </summary>
        public string Value { get; set; }

        /// <summary>
        /// Gets or sets the store for which this setting is valid. 0 is set when the setting is for all stores
        /// </summary>
        public int StoreId { get; set; }

        public string StoreName { get; set; }

        public int? TenantId { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
