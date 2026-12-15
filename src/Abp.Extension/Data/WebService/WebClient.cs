namespace Abp.Data.WebService;

public class WebClient
{
    public string SysId { get; set; }
    public string SubSysId { get; set; }

    public string BranchId { get; set; }

    /// <summary>
    /// 客户端类型
    /// </summary>
    public string ClientType { get; set; }

    public long? UserId { get; set; }

    /// <summary>
    /// 两种途径获得：
    /// 1、通过UserId获取
    /// 2、登录时传入用户名，然后通过Claims获取
    /// </summary>
    public string UserName { get; set; }

    public string Token { get; set; }

    public WebClient()
    {
    }

    public WebClient(string sysId, string subSysId, string branchId, string clientType, string userName = "")
    {
        SysId = sysId;
        SubSysId = subSysId;
        BranchId = branchId;
        ClientType = clientType;
        UserName = userName;
    }
}