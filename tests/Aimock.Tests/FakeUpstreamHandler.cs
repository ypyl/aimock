using System.Net;
using System.Text;

namespace Aimock.Tests;

/// <summary>Stands in for the real OpenAI endpoint, so record mode is tested without network.</summary>
public sealed class FakeUpstreamHandler(string cannedResponseBody, string contentType = "application/json")
    : DelegatingHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(cannedResponseBody, Encoding.UTF8, contentType),
        };
        return Task.FromResult(response);
    }
}
