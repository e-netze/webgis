using System.Net;
using System.Net.Http.Headers;

using E.Standard.Web.Abstractions;
using E.Standard.Web.Handlers;

namespace E.Standard.Web.Test;

public class UntrustedRedirectHandlerTests
{
    [Fact]
    public async Task Redirect_ToNotAllowedHost_Throws()
    {
        var client = CreateClient(new FakeGuard("internal.local"),
            req => req.RequestUri!.Host == "public.example"
                ? Redirect("http://internal.local/secret")
                : new HttpResponseMessage(HttpStatusCode.OK));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetAsync("http://public.example/start"));
    }

    [Fact]
    public async Task Redirect_ToAllowedHost_IsFollowed_WithoutAuthorizationHeader()
    {
        HttpRequestMessage? lastRequest = null;
        var client = CreateClient(new FakeGuard(),
            req =>
            {
                lastRequest = req;
                return req.RequestUri!.Host == "a.example"
                    ? Redirect("https://b.example/image.png")
                    : new HttpResponseMessage(HttpStatusCode.OK);
            });

        var request = new HttpRequestMessage(HttpMethod.Get, "http://a.example/start");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token");
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("b.example", lastRequest!.RequestUri!.Host);
        Assert.Null(lastRequest.Headers.Authorization);
    }

    [Fact]
    public async Task TooManyRedirects_Throws()
    {
        var client = CreateClient(new FakeGuard { MaxRedirects = 2 }, req => Redirect("http://a.example/loop"));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://a.example/start"));
    }

    private static HttpClient CreateClient(IUntrustedHostGuard guard, Func<HttpRequestMessage, HttpResponseMessage> respond)
        => new HttpClient(new UntrustedRedirectHandler(guard) { InnerHandler = new FakeHandler(respond) });

    private static HttpResponseMessage Redirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location);
        return response;
    }

    private class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond(request));
    }

    private class FakeGuard(params string[] forbiddenHosts) : IUntrustedHostGuard
    {
        public int MaxRedirects { get; set; } = 5;

        public bool IsUntrusted(Uri uri) => true;

        public Task EnsureAllowedAsync(Uri uri, CancellationToken cancellationToken = default)
            => forbiddenHosts.Contains(uri.Host) ? throw new InvalidOperationException("not allowed") : Task.CompletedTask;

        public Task<bool> TryAddFollowUpUrlAsync(Uri followUp, CancellationToken cancellationToken = default)
            => Task.FromResult(!forbiddenHosts.Contains(followUp.Host));

        public ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
