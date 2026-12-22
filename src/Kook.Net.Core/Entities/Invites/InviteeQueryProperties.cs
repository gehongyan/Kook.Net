namespace Kook;

/// <summary>
///     指定受邀用户的分页和筛选条件。
/// </summary>
public class InviteeQueryProperties
{
    /// <summary> 获取或设置从 1 开始的页码。 </summary>
    public int Page { get; set; } = 1;

    /// <summary> 获取或设置每页请求的用户数量，默认为 50。 </summary>
    public int PageSize { get; set; } = 50;

    /// <summary> 获取或设置用户状态。未指定时返回所有状态的用户。 </summary>
    public InviteeStatus? Status { get; set; }

    /// <summary> 获取或设置加入时间范围的起点，按传入的日期和时间查询，不转换时区。 </summary>
    public DateTime? StartTime { get; set; }

    /// <summary> 获取或设置加入时间范围的终点，按传入的日期和时间查询，不转换时区。 </summary>
    public DateTime? EndTime { get; set; }
}
