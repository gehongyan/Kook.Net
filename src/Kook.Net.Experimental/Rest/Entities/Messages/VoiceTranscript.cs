namespace Kook.Rest;

/// <summary>
///     表示一次频道语音转写请求的结果。
/// </summary>
public sealed class VoiceTranscript
{
    internal VoiceTranscript(VoiceTranscriptStatus status, string? text)
    {
        Status = status;
        Text = text;
    }

    /// <summary>
    ///     获取服务端返回的转写状态值。
    /// </summary>
    public VoiceTranscriptStatus Status { get; }

    /// <summary>
    ///     获取服务端返回的转写文本。
    /// </summary>
    public string? Text { get; }
}
