namespace Kook.Rest;

/// <summary>
///     表示语音转写的状态。
/// </summary>
public enum VoiceTranscriptStatus
{
    /// <summary>
    ///     正在转写。
    /// </summary>
    Processing = 1,

    /// <summary>
    ///     转写完成。
    /// </summary>
    Completed = 2
}
