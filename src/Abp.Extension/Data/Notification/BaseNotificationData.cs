using System;
using Abp.Notifications;

namespace Abp.Data.Notification;

[Serializable]
public class BaseNotificationData : NotificationData
{
    /// <summary>
    /// 通知标题
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// 通知内容
    /// </summary>
    public string Message { get; set; }

    public BaseNotificationData() { }

    public BaseNotificationData(string title, string message)
    {
        Title = title;
        Message = message;
    }
}