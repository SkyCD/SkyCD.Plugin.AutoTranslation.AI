using System;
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
    [InlineData(typeof(AiAgentNotStartedException), TranslationSettingsText.TestAgentStart)]
    [InlineData(typeof(AiAuthenticationRequiredException), TranslationSettingsText.TestAuthenticationRequired)]
    [InlineData(typeof(AiTimedOutException), TranslationSettingsText.TestTimeout)]
    [InlineData(typeof(AiTargetUnavailableException), TranslationSettingsText.TestUnavailable)]
    [InlineData(typeof(AiEmptyResultException), TranslationSettingsText.TestEmptyResult)]
    [InlineData(typeof(AiNetworkUnreachableException), TranslationSettingsText.TestNetwork)]
    [InlineData(typeof(AiRateLimitedException), TranslationSettingsText.TestQuota)]
    [InlineData(typeof(AiRequestRejectedException), TranslationSettingsText.TestRejected)]
    [InlineData(typeof(AiUnknownFailureException), TranslationSettingsText.TestFailed)]
    public async Task AiFailuresReturnActionableFeedback(Type failureType, string expected)
    {
        Assert.Equal(expected, await TranslationProviderTest.RunAsync(Settings(), new FailingAi(failureType),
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

    private sealed class FailingAi(Type failureType) : IArtifactIntelligentServicesProvider
    {
        public IReadOnlyList<IArtificialIntelligenceService> AvailableAIServiceProviders => [new TestAIService("plugin/model", "Test model", "Local", AskAsync)];

        private Task<string> AskAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromException<string>((Exception)Activator.CreateInstance(failureType, [null])!);
    }

    private sealed class EmptyAi : IArtifactIntelligentServicesProvider
    {
        public IReadOnlyList<IArtificialIntelligenceService> AvailableAIServiceProviders => [new TestAIService("plugin/model", "Test model", "Local", AskAsync)];

        private Task<string> AskAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromResult("   ");
    }
}
