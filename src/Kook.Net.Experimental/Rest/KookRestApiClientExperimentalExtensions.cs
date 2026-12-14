using Kook.API;
using Kook.API.Rest;
using Kook.Net.Queue;

namespace Kook.Rest.Extensions;

internal static class KookRestApiClientExperimentalExtensions
{
    #region Guilds

    public static IAsyncEnumerable<IReadOnlyCollection<Guild>> GetAdminGuildsAsync(this KookRestApiClient client,
        int limit = KookConfig.MaxItemsPerBatchByDefault, int fromPage = 1, RequestOptions? options = null)
    {
        options = RequestOptions.CreateOrClone(options);
        KookRestApiClient.BucketIds ids = new();
        return client.SendPagedAsync<Guild>(HttpMethod.Get,
            (pageSize, page) => $"guild/list?page_size={pageSize}&page={page}&type=admin",
            ids, ClientBucketType.SendEdit, new PageMeta(fromPage, limit), options);
    }

    public static IAsyncEnumerable<IReadOnlyCollection<GuildSecurityItem>> GetGuildSecurityItemsAsync(this KookRestApiClient client,
        ulong guildId, int limit = 50, int fromPage = 1, RequestOptions? options = null)
    {
        options = RequestOptions.CreateOrClone(options);
        KookRestApiClient.BucketIds ids = new(guildId);
        return client.SendPagedAsync<GuildSecurityItem>(HttpMethod.Get,
            (pageSize, page) => $"guild-security?guild_id={guildId}&page_size={pageSize}&page={page}",
            ids, ClientBucketType.SendEdit, new PageMeta(fromPage, limit), options);
    }

    public static async Task<GuildSecurityItem> CreateGuildSecurityItemAsync(this KookRestApiClient client,
        CreateGuildSecurityItemParams args,
        RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        return await client.SendJsonAsync<GuildSecurityItem>(HttpMethod.Post,
                () => $"guild-security/create", args, ids, ClientBucketType.SendEdit, false, null, options)
            .ConfigureAwait(false);
    }

    public static async Task<GuildSecurityItem> UpdateGuildSecurityItemAsync(this KookRestApiClient client,
        UpdateGuildSecurityItemParams args,
        RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        Preconditions.NotNullOrWhitespace(args.Id, nameof(args.Id));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        return await client.SendJsonAsync<GuildSecurityItem>(HttpMethod.Post,
                () => $"guild-security/update", args, ids, ClientBucketType.SendEdit, false, null, options)
            .ConfigureAwait(false);
    }

    public static async Task DeleteGuildSecurityItemAsync(this KookRestApiClient client,
        DeleteGuildSecurityItemParams args, RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        Preconditions.NotNullOrWhitespace(args.Id, nameof(args.Id));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        await client.SendJsonAsync(HttpMethod.Post,
                () => $"guild-security/delete", args, ids, ClientBucketType.SendEdit, null, options)
            .ConfigureAwait(false);
    }

    public static IAsyncEnumerable<IReadOnlyCollection<GuildSecurityWordfilterItem>> GetGuildSecurityWordfilterItemsAsync(
        this KookRestApiClient client, ulong guildId, int limit = 50, int fromPage = 1, RequestOptions? options = null)
    {
        options = RequestOptions.CreateOrClone(options);
        KookRestApiClient.BucketIds ids = new();
        return client.SendPagedAsync<GuildSecurityWordfilterItem>(HttpMethod.Get,
            (pageSize, page) => $"guild-security/word-filter-list?guild_id={guildId}&page_size={pageSize}&page={page}",
            ids, ClientBucketType.SendEdit, new PageMeta(fromPage, limit), options);
    }

    public static async Task<GuildSecurityWordfilterItem> CreateGuildWordfilterItemAsync(this KookRestApiClient client,
        CreateGuildWordfilterItemParams args, RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        return await client.SendJsonAsync<GuildSecurityWordfilterItem>(HttpMethod.Post,
                () => $"guild-security/word-filter-create", args, ids, ClientBucketType.SendEdit, false, null, options)
            .ConfigureAwait(false);
    }

    public static async Task<GuildSecurityWordfilterItem> UpdateGuildWordfilterItemAsync(this KookRestApiClient client,
        UpdateGuildWordfilterItemParams args, RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        Preconditions.NotNullOrWhitespace(args.Id, nameof(args.Id));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        return await client.SendJsonAsync<GuildSecurityWordfilterItem>(HttpMethod.Post,
                () => $"guild-security/word-filter-update", args, ids, ClientBucketType.SendEdit, false, null, options)
            .ConfigureAwait(false);
    }

    public static async Task DeleteGuildWordfilterAsync(this KookRestApiClient client,
        DeleteGuildContentFilterParams args, RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotEqual(0, args.GuildId, nameof(args.GuildId));
        Preconditions.NotNullOrWhitespace(args.Id, nameof(args.Id));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(args.GuildId);
        await client.SendJsonAsync(HttpMethod.Post,
                () => $"guild-security/word-filter-delete", args, ids, ClientBucketType.SendEdit, null, options)
            .ConfigureAwait(false);
    }

    #endregion

    #region Messages

    public static async Task ValidateCardsAsync(this KookRestApiClient client,
        ValidateCardsParams args, RequestOptions? options = null)
    {
        Preconditions.NotNull(args, nameof(args));
        Preconditions.NotNullOrEmpty(args.Content, nameof(args.Content));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new();
        await client.SendJsonAsync(HttpMethod.Post,
                () => $"message/check-card", args, ids, ClientBucketType.Unbucketed, null, options)
            .ConfigureAwait(false);
    }

    #endregion

    #region Threads

    public static async Task<IReadOnlyCollection<API.Rest.ThreadTag>> QueryThreadTagsAsync(this KookRestApiClient client,
        string keyword, RequestOptions? options = null)
    {
        Preconditions.NotNullOrEmpty(keyword, nameof(keyword));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new();
        string escapedKeyword = Uri.EscapeDataString(keyword);
        return await client.SendAsync<IReadOnlyCollection<API.Rest.ThreadTag>>(HttpMethod.Get,
                () => $"guild-recommend-tag/thread-index?name={escapedKeyword}",
                ids, ClientBucketType.Unbucketed, false, options)
            .ConfigureAwait(false);
    }

    #endregion

    #region Assets

    public static async Task<GetVoiceTranscriptResponse> GetVoiceTranscriptAsync(this KookRestApiClient client,
        GetVoiceTranscriptParams args, RequestOptions? options = null)
    {
        Preconditions.NotEqual(args.ChannelId, 0, nameof(args.ChannelId));
        Preconditions.NotEqual(args.MessageId, Guid.Empty, nameof(args.MessageId));
        Preconditions.NotEqual(args.MediaId, 0, nameof(args.MediaId));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new(channelId: args.ChannelId);
        return await client.SendJsonAsync<GetVoiceTranscriptResponse>(HttpMethod.Post,
                () => "asset/voice-transcript", args, ids, ClientBucketType.Unbucketed, false, null, options)
            .ConfigureAwait(false);
    }

    #endregion

    #region Voice

    public static async Task<GetVoiceGatewayResponse> GetVoiceGatewayAsync(this KookRestApiClient client,
        ulong channelId, RequestOptions? options = null)
    {
        Preconditions.NotEqual(channelId, 0, nameof(channelId));
        options = RequestOptions.CreateOrClone(options);

        KookRestApiClient.BucketIds ids = new();
        return await client.SendAsync<GetVoiceGatewayResponse>(HttpMethod.Get,
                () => $"gateway/voice?channel_id={channelId}",
                ids, ClientBucketType.Unbucketed, false, options)
            .ConfigureAwait(false);
    }

    #endregion
}
