using System.Collections.Generic;

namespace Abp.Data.WebService;

public class ClientType
{
    public string Id { get; set; }

    public string Name { get; set; }

    public ClientType(string id, string name)
    {
        Id = id;
        Name = name;
    }

    public static List<ClientType> GetAll()
    {
        return new List<ClientType>()
        {
            new ClientType("1", "程序端"),
            new ClientType("3", "网页端"),
            new ClientType("2", "微信端"),
            new ClientType("4", "微信小程序"),
            new ClientType("5", "移动端")
        };
    }

    public static string GetName(string clientType)
    {
        var item = GetAll().Find(x => x.Id == clientType);
        if (item == null) return clientType;

        return item.Name;
    }
}

public class ClientTypeValue
{
    /// <summary>
    /// 桌面程序端
    /// </summary>
    public const string Desktop = "1";

    /// <summary>
    /// 网页端
    /// </summary>
    public const string Web = "3";

    /// <summary>
    /// 微信公众号
    /// </summary>
    public const string WxOfficial = "2";

    /// <summary>
    /// 微信小程序
    /// </summary>
    public const string MiniProgram = "4";

    /// <summary>
    /// 移动端
    /// </summary>
    public const string Mobile = "5";
}
