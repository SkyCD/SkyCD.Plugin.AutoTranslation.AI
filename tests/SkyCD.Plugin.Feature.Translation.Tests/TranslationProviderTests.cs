using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.Plugin.Feature.Translation.Translation;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using Xunit;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.Translation.Tests;

public sealed class TranslationProviderTests
{
    [Fact]
    public async Task SelectedAiBackendReceivesOnlyTheSuppliedTranslationValues()
    {
        using var client = new HttpClient();
        var aiText = new RecordingAiText();
        var provider = new TranslationTestClient(client, aiText);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "ai:provider/model" });

        var result = await provider.TranslateAsync(["Story"], "lt", CancellationToken.None);

        Assert.Equal("Istorija", Assert.Single(result));
        var request = Assert.Single(aiText.Requests);
        Assert.Equal("provider/model", request.TargetId);
        Assert.Equal("Story", request.Input);
        Assert.Contains("Lithuanian", request.Instructions);
    }

    [Theory]
    [InlineData("google", "https://translation.googleapis.com/language/translate/v2")]
    [InlineData("deepl-free", "https://api-free.deepl.com/v2/translate")]
    [InlineData("deepl-pro", "https://api.deepl.com/v2/translate")]
    [InlineData("azure", "https://api.cognitive.microsofttranslator.com/translate?api-version=3.0&to=lt")]
    public async Task ExplicitMethodUsesItsSavedCredentials(string backend, string endpoint)
    {
        using var client = new HttpClient(new TranslationHandler(backend, endpoint));
        var settings = new Dictionary<string, string?>
        {
            ["backend"] = "google-web",
            [$"{backend}.apiKey"] = "test-key",
            ["azure.region"] = "westeurope"
        };
        var method = TranslationBackend.All.Single(candidate => candidate.Id == backend);

        var result = await new TranslationClient(httpClient: client).TranslateAsync(
            settings, ["Story"], null, "lt", CancellationToken.None, method);

        Assert.Equal("Istorija", Assert.Single(result));
    }

    [Fact]
    public async Task KeylessWebProviderSendsAnUnauthenticatedGetAndJoinsTranslatedSegments()
    {
        using var handler = new WebEndpointHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("translate.googleapis.com", request.RequestUri!.Host);
            Assert.Equal("/translate_a/single", request.RequestUri.AbsolutePath);
            var query = request.RequestUri.Query;
            Assert.Contains("client=gtx", query);
            Assert.Contains("sl=auto", query);
            Assert.Contains("dt=t", query);
            Assert.Contains("tl=lt", query);
            Assert.Contains("q=Story", query);
            Assert.False(request.Headers.Contains("x-goog-api-key"));
            Assert.False(request.Headers.Contains("Authorization"));
            return Task.FromResult(WebResponse(
                """[[["Istori","Story",null,null,10],["ja."," already",null,null,10]],null,"en"]"""));
        });
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var result = await provider.TranslateAsync(["Story"], "lt", CancellationToken.None);

        Assert.Equal("Istorija.", Assert.Single(result));
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task KeylessWebProviderTranslatesEachValueInOrderWithOneRequest()
    {
        using var handler = new WebEndpointHandler(request =>
        {
            var value = QueryValue(request.RequestUri!, "q");
            return Task.FromResult(WebResponse($$"""[[["{{value}} (lt)","{{value}}"]]]"""));
        });
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var translated = await provider.TranslateAsync(["Story", "Cover"], "lt", CancellationToken.None);

        Assert.Equal(["Story (lt)", "Cover (lt)"], translated);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task KeylessWebProviderRetriesThrottledRequests()
    {
        var attempts = 0;
        using var handler = new WebEndpointHandler(_ => Task.FromResult(++attempts switch
        {
            1 => new HttpResponseMessage(HttpStatusCode.TooManyRequests),
            2 => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => WebResponse("""[[["Istorija","Story"]]]""")
        }));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var result = await provider.TranslateAsync(["Story"], "lt", CancellationToken.None);

        Assert.Equal("Istorija", Assert.Single(result));
        Assert.Equal(3, handler.RequestCount);
    }

    [Fact]
    public async Task KeylessWebProviderReportsThrottlingAfterBoundedRetries()
    {
        using var handler = new WebEndpointHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests)));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("throttling requests", exception.Message);
        Assert.Equal(3, handler.RequestCount);
    }

    [Theory]
    [InlineData("<html><body>Sorry...</body></html>")]
    [InlineData("{\"sentences\":[]}")]
    [InlineData("[]")]
    public async Task KeylessWebProviderReportsAnUnexpectedResponse(string response)
    {
        using var handler = new WebEndpointHandler(_ => Task.FromResult(WebResponse(response)));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("unexpected response", exception.Message);
    }

    [Fact]
    public async Task KeylessWebProviderReportsAnUnreachableEndpoint()
    {
        using var handler = new WebEndpointHandler(_ =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("The network is offline.")));
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?> { ["backend"] = "google-web" });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Story"], "lt", CancellationToken.None));

        Assert.Contains("could not be reached", exception.Message);
    }

    [Theory]
    [InlineData("google", "{\"data\":{\"translations\":[{\"translatedText\":\"\"}]}}")]
    [InlineData("google", "{\"data\":{\"translations\":[{\"translatedText\":\"   \"}]}}")]
    [InlineData("azure", "[{\"translations\":[{\"text\":\"\"}]}]")]
    [InlineData("azure", "[{\"translations\":[{\"text\":\"   \"}]}]")]
    [InlineData("deepl-free", "{\"translations\":[{\"text\":\"\"}]}")]
    [InlineData("deepl-free", "{\"translations\":[{\"text\":\"   \"}]}")]
    [InlineData("deepl-pro", "{\"translations\":[{\"text\":\"\"}]}")]
    [InlineData("deepl-pro", "{\"translations\":[{\"text\":\"   \"}]}")]
    [InlineData("google-web", "[[[null]]]")]
    [InlineData("google-web", "[[[\"   \"]],null,\"en\"]")]
    public async Task ProviderRejectsBlankTranslationResults(string backend, string response)
    {
        using var client = new HttpClient(new FixedResponseHandler(response));
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Hello world"], "de", CancellationToken.None));

        Assert.Contains("service returned an empty result", exception.Message);
    }

    [Fact]
    public async Task MicrosoftProviderRejectsMissingTranslationEntry()
    {
        using var client = new HttpClient(new FixedResponseHandler("[{\"translations\":[]}]"));
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = "azure",
            ["azure.apiKey"] = "test-key"
        });

        var exception = await Assert.ThrowsAnyAsync<InvalidOperationException>(
            () => provider.TranslateAsync(["Hello world"], "de", CancellationToken.None));

        Assert.Contains("service returned an empty result", exception.Message);
    }

    [Theory]
    [InlineData("azure", 26000, 'a', 2, 2)]
    [InlineData("google", 48000, 'a', 3, 2)]
    [InlineData("google", 12000, 'é', 3, 3)]
    public async Task ProviderBatchesWithinRequestLimitsInOrder(
        string backend, int length, char character, int count, int expectedRequests)
    {
        using var handler = new RequestLimitHandler(backend);
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });
        var values = Enumerable.Range(0, count).Select(index => index + new string(character, length)).ToArray();

        var translated = await provider.TranslateAsync(values, "lt", CancellationToken.None);

        Assert.Equal(Enumerable.Range(0, count).Select(index => index.ToString(CultureInfo.InvariantCulture)), translated);
        Assert.Equal(expectedRequests, handler.RequestCount);
    }

    [Theory]
    [InlineData("azure", 50_001)]
    [InlineData("google", 100_000)]
    [InlineData("google-web", 4_001)]
    public async Task IndividuallyOversizedValueFailsBeforeSending(string backend, int length)
    {
        using var handler = new RequestLimitHandler(backend);
        using var client = new HttpClient(handler);
        var provider = new TranslationTestClient(client);
        provider.ApplySettings(new Dictionary<string, string?>
        {
            ["backend"] = backend,
            [$"{backend}.apiKey"] = "test-key"
        });

        var failure = await Assert.ThrowsAnyAsync<InvalidOperationException>(() =>
            provider.TranslateAsync([new string('a', length)], "lt", CancellationToken.None));

        Assert.Contains("request limit", failure.Message);
        Assert.Equal(0, handler.RequestCount);
    }

    private sealed class RecordingAiText : IArtifactIntelligentService
    {
        public List<TestAIRequest> Requests { get; } = [];

        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices =>
            new Dictionary<string, IArtificialIntelligenceService> { ["provider/model"] = new TestAIService("provider/model", "Test model", "Local", GenerateAsync) };

        public async Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            Assert.Equal("provider/model", aiServiceId);
            return new AIResponse(await GenerateAsync(text, instructions, cancellationToken));
        }

        private Task<string> GenerateAsync(string input, string? instructions, CancellationToken cancellationToken)
        {
            Requests.Add(new TestAIRequest("provider/model", instructions, input));
            return Task.FromResult("Istorija");
        }
    }

    private static HttpResponseMessage WebResponse(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };

    private static string QueryValue(Uri uri, string name)
    {
        foreach (var pair in uri.Query.TrimStart('?').Split('&'))
        {
            var separator = pair.IndexOf('=');
            if (separator > 0 && pair[..separator] == name)
            {
                return Uri.UnescapeDataString(pair[(separator + 1)..]);
            }
        }

        throw new InvalidOperationException($"The request has no '{name}' query parameter.");
    }

    private sealed class WebEndpointHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return send(request);
        }
    }

    private sealed class RequestLimitHandler(string backend) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            var bytes = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
            using var json = JsonDocument.Parse(bytes);
            var azure = backend == "azure";
            var values = azure
                ? json.RootElement.EnumerateArray().Select(item => item.GetProperty("Text").GetString()!).ToArray()
                : json.RootElement.GetProperty("q").EnumerateArray().Select(item => item.GetString()!).ToArray();
            if (azure ? values.Sum(value => value.Length) > 50_000 : bytes.Length > 100_000)
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            var response = azure
                ? JsonSerializer.Serialize(values.Select(value => new { translations = new[] { new { text = value[..1] } } }))
                : JsonSerializer.Serialize(new { data = new { translations = values.Select(value => new { translatedText = value[..1] }) } });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) };
        }
    }

    private sealed class TranslationHandler(string backend, string endpoint) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal(endpoint, request.RequestUri!.AbsoluteUri);
            using var body = JsonDocument.Parse(request.Content!.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult());
            var root = body.RootElement;
            string response;
            switch (backend)
            {
                case "azure":
                    Assert.Equal("test-key", Assert.Single(request.Headers.GetValues("Ocp-Apim-Subscription-Key")));
                    Assert.Equal("westeurope", Assert.Single(request.Headers.GetValues("Ocp-Apim-Subscription-Region")));
                    Assert.Equal("Story", root[0].GetProperty("Text").GetString());
                    response = """[{"translations":[{"text":"Istorija","to":"lt"}]}]""";
                    break;
                case "deepl-free":
                case "deepl-pro":
                    Assert.Equal("DeepL-Auth-Key test-key", Assert.Single(request.Headers.GetValues("Authorization")));
                    Assert.Equal("LT", root.GetProperty("target_lang").GetString());
                    Assert.Equal("Story", root.GetProperty("text")[0].GetString());
                    response = """{"translations":[{"text":"Istorija"}]}""";
                    break;
                default:
                    Assert.Equal("test-key", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
                    Assert.Equal("lt", root.GetProperty("target").GetString());
                    Assert.Equal("text", root.GetProperty("format").GetString());
                    Assert.Equal("Story", root.GetProperty("q")[0].GetString());
                    response = """{"data":{"translations":[{"translatedText":"Istorija"}]}}""";
                    break;
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
        }
    }

    private sealed class FixedResponseHandler(string response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response)
            });
    }
}
