using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using Xunit;

namespace SkyCD.Plugin.Feature.Translation.Tests;

/// <summary>Issue #2563: the Translation test reports why an AI backend failed, not just that it did.</summary>
public sealed class TranslationProviderAiFailureTests
{
    [Theory]
    [InlineData(AiFailureKind.AgentNotStarted, TranslationSettingsText.TestAgentStart)]
    [InlineData(AiFailureKind.AuthenticationRequired, TranslationSettingsText.TestAuthenticationRequired)]
    [InlineData(AiFailureKind.TimedOut, TranslationSettingsText.TestTimeout)]
    [InlineData(AiFailureKind.TargetUnavailable, TranslationSettingsText.TestUnavailable)]
    [InlineData(AiFailureKind.EmptyResult, TranslationSettingsText.TestEmptyResult)]
    [InlineData(AiFailureKind.NetworkUnreachable, TranslationSettingsText.TestNetwork)]
    [InlineData(AiFailureKind.RateLimited, TranslationSettingsText.TestQuota)]
    [InlineData(AiFailureKind.RequestRejected, TranslationSettingsText.TestRejected)]
    [InlineData(AiFailureKind.Unknown, TranslationSettingsText.TestFailed)]
    public async Task AiFailuresReturnActionableFeedback(AiFailureKind kind, string expected)
    {
        Assert.Equal(expected, await TranslationProviderTest.RunAsync(Settings(), new FailingAi(kind),
            CancellationToken.None));
    }

    [Fact]
    public async Task AiEmptyResponseReturnsActionableFeedback()
    {
        Assert.Equal(TranslationSettingsText.TestEmptyResult,
            await TranslationProviderTest.RunAsync(Settings(), new EmptyAi(), CancellationToken.None));
    }

    private static Dictionary<string, string?> Settings() =>
        new() { ["backend"] = "ai:plugin/model" };

    private sealed class FailingAi(AiFailureKind kind) : IArtifactIntelligentServicesProvider
    {
        public IReadOnlyList<IAIService> AvailableAIServiceProviders => [new TestAIService("plugin/model", "Test model", "Local", AskAsync)];

        private Task<string> AskAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromException<string>(new AiGenerationException(kind, "safe reason"));
    }

    private sealed class EmptyAi : IArtifactIntelligentServicesProvider
    {
        public IReadOnlyList<IAIService> AvailableAIServiceProviders => [new TestAIService("plugin/model", "Test model", "Local", AskAsync)];

        private Task<string> AskAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromResult("   ");
    }
}
