namespace Kook;

/// <summary>
///     表示受邀用户在服务器中的状态。
/// </summary>
public enum InviteeStatus
{
    /// <summary> 用户仍在服务器中。 </summary>
    Joined = 0,

    /// <summary> 用户已退出服务器。 </summary>
    Left = 254
}
