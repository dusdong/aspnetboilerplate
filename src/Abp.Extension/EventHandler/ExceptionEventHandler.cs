using Abp.Dependency;
using Abp.Events.Bus.Exceptions;
using Abp.Events.Bus.Handlers;
using Castle.Core.Logging;

namespace Abp.EventHandler;

public class ExceptionEventHandler : IEventHandler<AbpHandledExceptionData>, ITransientDependency
{
    #region ctor

    private readonly ILogger _logger;

    public ExceptionEventHandler(ILogger logger)
    {
        _logger = logger;
    }

    #endregion

    public void HandleEvent(AbpHandledExceptionData eventData)
    {
        _logger.Error($"错误信息：{eventData.Exception.Message}，StackTrace：{eventData.Exception.StackTrace}");
    }
}