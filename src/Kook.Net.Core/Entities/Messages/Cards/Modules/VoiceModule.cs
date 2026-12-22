namespace Kook;

/// <summary>
///     语音模块，可用于 <see cref="ICard"/> 中。
/// </summary>
public sealed class VoiceModule : IMediaModule
{
    internal VoiceModule(string source, string? title, ulong? mediaId, TimeSpan? duration,
        bool isChatVoice, int? size, bool? external, bool? canDownload)
    {
        Source = source;
        Title = title;
        MediaId = mediaId;
        Duration = duration;
        IsChatVoice = isChatVoice;
        Size = size;
        External = external;
        CanDownload = canDownload;
    }

    /// <inheritdoc />
    public ModuleType Type => ModuleType.Voice;

    /// <inheritdoc />
    public string Source { get; }

    /// <inheritdoc />
    public string? Title { get; }

    /// <summary>
    ///     获取语音的媒体 ID。
    /// </summary>
    public ulong? MediaId { get; }

    /// <summary>
    ///     获取语音的时长。
    /// </summary>
    public TimeSpan? Duration { get; }

    /// <summary>
    ///     获取此语音是否为聊天语音。
    /// </summary>
    public bool IsChatVoice { get; }

    /// <summary>
    ///     获取语音文件的大小，以字节为单位。
    /// </summary>
    public int? Size { get; }

    /// <summary>
    ///     获取此语音是否使用外部资源。
    /// </summary>
    public bool? External { get; }

    /// <summary>
    ///     获取此语音是否可以下载。
    /// </summary>
    public bool? CanDownload { get; }
}
