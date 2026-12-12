using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Abp.Web.MVC;

/// <summary>
/// 将已处理的控制器异常以 HTTP 500 和 JSON 消息返回。
/// </summary>
public class HandleJsonExceptionAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext filterContext)
    {
        ArgumentNullException.ThrowIfNull(filterContext);
        filterContext.ExceptionHandled = true;
        var response = filterContext.HttpContext.Response;
        response.Clear();
        response.StatusCode = StatusCodes.Status500InternalServerError;
        filterContext.Result = new JsonResult(filterContext.Exception.Message);
    }
}
