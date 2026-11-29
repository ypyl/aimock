using System.Net;
using System.Text;
using System.Text.Json;
using Aimock;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace Aimock.Tests;

/// <summary>Proves the library mounts in a host that never references the
/// executable: the endpoints serve with no second process and no port.</summary>
public sealed class EmbeddingTests : IDisposable
{
    private readonly WebApplication _app;

    public EmbeddingTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAimock();
        _app = builder.Build();
        _app.MapAimock();
        _app.StartAsync().GetAwaiter().GetResult();
    }

    [Fact(DisplayName = "A host that adds aimock serves chat completions")]
    public async Task A_host_that_adds_aimock_serves_chat_completions()
    {
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            messages = new[] { new { role = "user", content = "embedded hello" } },
        });

        var response = await _app.GetTestClient().PostAsync(
            "/v1/chat/completions",
            new StringContent(body, Encoding.UTF8, "application/json"));
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = JsonDocument.Parse(responseBody).RootElement;
        Assert.Equal("chat.completion", root.GetProperty("object").GetString());
        Assert.Contains(
            "embedded hello",
            root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString());
    }

    [Fact(DisplayName = "A host that adds aimock serves responses")]
    public async Task A_host_that_adds_aimock_serves_responses()
    {
        var body = JsonSerializer.Serialize(new
        {
            model = "gpt-4o-mini",
            input = new object[]
            {
                new
                {
                    role = "user",
                    content = new object[] { new { type = "input_text", text = "embedded responses" } },
                },
            },
        });

        var response = await _app.GetTestClient().PostAsync(
            "/v1/responses",
            new StringContent(body, Encoding.UTF8, "application/json"));
        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = JsonDocument.Parse(responseBody).RootElement;
        Assert.Equal("response", root.GetProperty("object").GetString());
        Assert.Equal("completed", root.GetProperty("status").GetString());
        var text = root.GetProperty("output")[0].GetProperty("content")[0].GetProperty("text").GetString();
        Assert.Contains("embedded responses", text);
    }

    public void Dispose()
    {
        _app.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }
}
