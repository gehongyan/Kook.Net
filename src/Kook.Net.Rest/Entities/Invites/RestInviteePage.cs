using System.Collections.Immutable;
using Kook.API.Rest;

namespace Kook.Rest;

/// <summary>
///     表示一页受邀用户及该邀请的汇总数据。
/// </summary>
public class RestInviteePage
{
    /// <summary> 获取当前页的受邀用户。 </summary>
    public IReadOnlyCollection<RestInvitee> Invitees { get; }

    /// <summary> 获取当前页码。 </summary>
    public int Page { get; }

    /// <summary> 获取每页的记录数。 </summary>
    public int PageSize { get; }

    /// <summary> 获取总页数。 </summary>
    public int TotalPages { get; }

    /// <summary> 获取符合查询条件的记录数。 </summary>
    public int Total { get; }

    /// <summary> 获取该邀请的受邀用户总数。 </summary>
    public int InviteeCount { get; }

    /// <summary> 获取仍在服务器中的受邀用户数量。 </summary>
    public int RetainedCount { get; }

    /// <summary> 获取已退出服务器的受邀用户数量。 </summary>
    public int DepartedCount { get; }

    internal RestInviteePage(GetInviteesResponse model)
    {
        Invitees = model.Items.Select(item => new RestInvitee(item)).ToImmutableArray();
        Page = model.Meta.Page;
        PageSize = model.Meta.PageSize;
        TotalPages = model.Meta.PageTotal;
        Total = model.Meta.Total;
        InviteeCount = model.Count;
        RetainedCount = model.KeepCount;
        DepartedCount = model.LossCount;
    }
}
