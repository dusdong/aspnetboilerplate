using Abp.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Abp.WebApi.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api/[namespace]/[controller]/[Action]")]
public class AbpApiController : AbpController
{
}
