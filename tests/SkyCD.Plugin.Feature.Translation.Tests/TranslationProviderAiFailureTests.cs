using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using Xunit;
using SkyCD.SDK.Services;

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

    private sealed class FailingAi(Type failureType) : IArtifactIntelligentService
    {
        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices =>
            new Dictionary<string, IArtificialIntelligenceService> { ["plugin/model"] = new TestAIService("plugin/model", "Test model", "Local", GenerateAsync) };

        public async Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            Assert.Equal("plugin/model", aiServiceId);
            return new AIResponse(await GenerateAsync(text, instructions, cancellationToken));
        }

        private Task<string> GenerateAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromException<string>((Exception)Activator.CreateInstance(failureType, [null])!);
    }

    private sealed class EmptyAi : IArtifactIntelligentService
    {
        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices =>
            new Dictionary<string, IArtificialIntelligenceService> { ["plugin/model"] = new TestAIService("plugin/model", "Test model", "Local", GenerateAsync) };

        public async Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            Assert.Equal("plugin/model", aiServiceId);
            return new AIResponse(await GenerateAsync(text, instructions, cancellationToken));
        }

        private Task<string> GenerateAsync(string input, string? instructions, CancellationToken cancellationToken) =>
            Task.FromResult("   ");
    }
}
