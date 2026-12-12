using System.Linq;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Abp.Web.MVC;

/// <summary>
/// 自定义路由约定：将 Namespace 转换成 路由前缀
/// 参照：https://docs.microsoft.com/zh-cn/aspnet/core/mvc/controllers/application-model?view=aspnetcore-6.0
/// </summary>
public class NamespaceRoutingConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            //查找带有 Route 属性 的 Controller
            var selector = controller.Selectors.SingleOrDefault(selector => selector.AttributeRouteModel != null);

            //如果路由属性中含有 [namespace]
            if (selector?.AttributeRouteModel?.Template != null && selector.AttributeRouteModel.Template.IndexOf("[namespace]") >= 0)
            {
                //取得 Namespace 中 Controllers 后面的值
                var path = controller.ControllerType.Namespace.Substring(controller.ControllerType.Namespace.IndexOf(".Controllers") + 12);

                //替换 [namespace]
                selector.AttributeRouteModel = new AttributeRouteModel()
                {
                    Template = selector.AttributeRouteModel.Template.Replace("/[namespace]", path.Replace('.', '/'))
                };
            }
        }
    }
}
