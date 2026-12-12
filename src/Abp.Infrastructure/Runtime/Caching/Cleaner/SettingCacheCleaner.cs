using Abp.Dependency;
using Abp.Events.Bus.Entities;
using Abp.Events.Bus.Handlers;
using Abp.Infrastructure.Settings;

namespace Abp.Runtime.Caching.Cleaner
{
    public class SettingCacheCleaner : IEventHandler<EntityChangedEventData<Setting>>, ITransientDependency
    {
        private readonly ICacheManager _cacheManager;

        public SettingCacheCleaner(ICacheManager cacheManager)
        {
            _cacheManager = cacheManager;
        }

        public void HandleEvent(EntityChangedEventData<Setting> eventData)
        {
            _cacheManager.LoadSetting<Setting>().Clear();

            _cacheManager.GetAllSettings().Clear();
        }
    }
}
