using Kook.Net.Rest;
using Kook.Rest;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Kook;

internal sealed class ApiTestHandler : HttpMessageHandler
{
    public const string User = """{"id":"1","username":"Bot","identify_num":"0001","avatar":"","bot":true}""";

    public Queue<string> Responses { get; } = new();
    public List<Uri> Requests { get; } = [];
    public List<string> Bodies { get; } = [];
    public List<HttpMethod> Methods { get; } = [];

    public async Task<KookRestClient> LoginAsync()
    {
        KookRestClient client = new(new KookRestConfig
        {
            DefaultRetryMode = RetryMode.AlwaysFail,
            RestClientProvider = DefaultRestClientProvider.Create(() => new HttpClient(this, false))
        });
        await client.LoginAsync(TokenType.Bot, "test", false);
        return client;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri!;
        string data;
        if (uri.AbsolutePath.EndsWith("/user/me", StringComparison.Ordinal))
            data = """{"id":"1","username":"Bot","identify_num":"0001","avatar":"","mobile_prefix":"86","mobile":"****","invited_count":7}""";
        else
        {
            Requests.Add(uri);
            Methods.Add(request.Method);
            Bodies.Add(request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            data = Responses.Dequeue();
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($$"""{"code":0,"message":"ok","data":{{data}}}""", Encoding.UTF8, "application/json")
        };
    }
}
