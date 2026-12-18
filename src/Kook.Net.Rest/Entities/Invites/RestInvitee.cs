namespace Kook.Rest;

/// <summary>
///     表示通过邀请链接加入服务器的一条用户记录。
/// </summary>
public class RestInvitee
{
    /// <summary> 获取服务器返回的用户展示名，可能已脱敏。 </summary>
    public string DisplayName { get; }

    /// <summary> 获取用户在服务器中的状态。 </summary>
    public InviteeStatus Status { get; }

    /// <summary> 获取用户加入服务器的时间。 </summary>
    public DateTimeOffset JoinedAt { get; }

    /// <summary> 获取用户的活跃时间。 </summary>
    public DateTimeOffset? ActiveAt { get; }

    internal RestInvitee(API.Rest.Invitee model)
    {
        DisplayName = model.ShowName;
        Status = model.Status;
        JoinedAt = model.JoinedAt;
        ActiveAt = model.ActiveAt;
    }
}
