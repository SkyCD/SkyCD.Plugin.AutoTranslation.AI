using SkyCD.Plugin.AutoTranslation.AI.Exceptions;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.ArtificialIntelligence;
using SkyCD.SDK.ArtificialIntelligence.Models;
using SkyCD.SDK.ArtificialIntelligence.Exceptions;
using Xunit;

namespace SkyCD.Plugin.AutoTranslation.AI.Tests;

public sealed class AiTranslatorTests
{
    [Fact]
    public void ListsOnlyConfiguredThinkingModelsUsingTheirQualifiedIds()
    {
        var catalog = new AiCatalog();
        var translator = new AiTranslator(catalog);
        Assert.Empty(translator.Methods);

        catalog.Services.Add("first/reasoning", new Model(true));
        catalog.Services.Add("second/reasoning", new Model(true));
        catalog.Services.Add("first/chat", new Model(false));
        catalog.Services.Add("first/unknown", new Model(null));

        Assert.Collection(translator.Methods,
            first =>
            {
                Assert.Equal("first/reasoning", first.Id);
                Assert.Equal("Model", first.Name);
            },
            second => Assert.Equal("second/reasoning", second.Id));
        Assert.Equal(["first/reasoning", "second/reasoning"], translator.ConfiguredMethodIds);

        catalog.Services.Remove("first/reasoning");
        Assert.Equal(["second/reasoning"], translator.ConfiguredMethodIds);
    }

    [Theory]
    [InlineData(null, "Detect the source language.")]
    [InlineData("en", "The source language is English.")]
    public async Task TranslatesThroughTheSelectedModel(string? sourceLanguage, string expectedSourceInstruction)
    {
        var catalog = new AiCatalog();
        catalog.Services.Add("provider/reasoning", new Model(true));
        var translator = new AiTranslator(catalog);
        using var cancellation = new CancellationTokenSource();

        var translated = await translator.TranslateAsync("provider/reasoning", "Hello", sourceLanguage, "de",
            cancellation.Token);

        Assert.Equal("Hallo", translated);
        Assert.Equal("provider/reasoning", catalog.RequestedModel);
        Assert.Equal("Hello", catalog.RequestedText);
        Assert.Contains("German", catalog.Instructions);
        Assert.Contains(expectedSourceInstruction, catalog.Instructions);
        Assert.Equal(cancellation.Token, catalog.RequestCancellation);
    }

    [Fact]
    public async Task RejectsAnUnconfiguredOrNonThinkingModel()
    {
        var catalog = new AiCatalog();
        var translator = new AiTranslator(catalog);
        catalog.Services.Add("provider/chat", new Model(false));

        await Assert.ThrowsAsync<AiTargetUnavailableException>(
            () => translator.TranslateAsync("provider/chat", "Hello", null, "de", TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<AiTargetUnavailableException>(
            () => translator.TranslateAsync("provider/missing", "Hello", null, "de", TestContext.Current.CancellationToken));
        Assert.Null(catalog.RequestedModel);
    }

    [Fact]
    public async Task RejectsABlankTranslation()
    {
        var catalog = new AiCatalog { Result = " " };
        catalog.Services.Add("provider/reasoning", new Model(true));

        await Assert.ThrowsAsync<AiEmptyResultException>(
            () => new AiTranslator(catalog).TranslateAsync("provider/reasoning", "Hello", null, "de", TestContext.Current.CancellationToken));
    }

    private sealed class AiCatalog : IArtifactIntelligentService
    {
        public Dictionary<string, IArtificialIntelligenceService> Services { get; } = new();
        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices => Services;
        public string Result { get; init; } = "Hallo";
        public string? RequestedModel { get; private set; }
        public string? RequestedText { get; private set; }
        public string? Instructions { get; private set; }
        public CancellationToken RequestCancellation { get; private set; }

        public Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            RequestedModel = aiServiceId;
            RequestedText = text;
            Instructions = instructions;
            RequestCancellation = cancellationToken;
            return Task.FromResult(new AIResponse(Result));
        }
    }

    private sealed class Model(bool? isThinking) : IArtificialIntelligenceService
    {
        public string Id => "model";
        public string Name => "Model";
        string IArtificialIntelligenceService.Model => Id;
        public AIReasoningLevel Reasoning => AIReasoningLevel.None;
        public bool? IsThinking => isThinking;
        public long ContextWindow => 0;
        public byte[] Icon => [];
        public string ProcessingLocation => "local";
        public IReadOnlyList<string> AttachmentMediaTypes => [];

        public Task<AIResponse> AskAsync(string text, string? instructions = null, AttachedFile[]? files = null,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new AIResponse("Unexpected direct request"));
    }
}
