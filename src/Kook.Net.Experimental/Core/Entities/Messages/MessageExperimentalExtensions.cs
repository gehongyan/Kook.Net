using Kook.API.Rest;
using Kook.Rest;
using Kook.Rest.Extensions;
using Kook.WebSocket;

namespace Kook;

/// <summary>
///     提供对 <see cref="IUserMessage"/> 的实验性方法。
/// </summary>
public static class MessageExperimentalExtensions
{
    /// <summary>
    ///     请求转写频道消息中第一条带有媒体 ID 的聊天语音。
    /// </summary>
    /// <remarks>
    ///     此接口尚未公开文档化。每次调用返回该次请求的转写状态及文本。
    /// </remarks>
    /// <param name="msg"> 要转写聊天语音的频道消息。 </param>
    /// <param name="options"> 发送请求时要使用的选项。 </param>
    /// <returns> 一个表示异步操作的任务，任务的结果为语音转写结果。 </returns>
    /// <exception cref="InvalidOperationException">
    ///     消息不包含聊天语音，或聊天语音缺少有效的媒体 ID。
    /// </exception>
    /// <exception cref="NotSupportedException">
    ///     消息不属于服务器频道，或消息实体不受支持。
    /// </exception>
    public static async Task<VoiceTranscript> GetVoiceTranscriptAsync(this IUserMessage msg,
        RequestOptions? options = null)
    {
        if (!msg.IsChatVoiceMessage())
            throw new InvalidOperationException("This message does not contain chat voice.");

        if (msg.Channel is not IGuildChannel)
            throw new NotSupportedException("Voice transcription is only supported for guild channel messages.");

        BaseKookClient client = msg switch
        {
            RestUserMessage restMessage => restMessage.Kook,
            SocketUserMessage socketMessage => socketMessage.Kook,
            _ => throw new NotSupportedException(
                "Voice transcription is only supported for RestUserMessage and SocketUserMessage.")
        };

        VoiceModule? voice = MessageExtensions.EnumerateChatVoiceModules(msg)
            .FirstOrDefault(module => module.MediaId is > 0);
        if (voice?.MediaId is not { } mediaId)
            throw new InvalidOperationException("This chat voice message does not contain a valid media ID.");

        GetVoiceTranscriptParams args = new() { ChannelId = msg.Channel.Id, MessageId = msg.Id, MediaId = mediaId };
        GetVoiceTranscriptResponse response = await client.ApiClient
            .GetVoiceTranscriptAsync(args, options).ConfigureAwait(false);
        return new VoiceTranscript(response.Status, response.Text);
    }
}
