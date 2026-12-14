using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Exceptions;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;

namespace SkyCD.Plugin.Feature.Translation.Configuration;

internal static class TranslationProviderTest
{
    public static async Task<string> RunAsync(IReadOnlyDictionary<string, string?> settings,
        IArtifactIntelligentServicesProvider? aiText, CancellationToken cancellationToken, HttpClient? client = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var backend = TranslationBackend.FromSettings(settings);
        if (backend.ApiKeySetting is { } key && string.IsNullOrWhiteSpace(settings.GetValueOrDefault(key)))
        {
            return TranslationSettingsText.TestMissingKey;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var testToken = timeout.Token;
        try
        {
            // AI targets can perform synchronous work before returning their task.
            return await Task.Run(async () =>
            {
                var translator = client is null ? new TranslationPlugin(aiText) : new TranslationPlugin(client, aiText);
                translator.ApplySettings(settings);
                if (backend.Id.StartsWith(TranslationBackend.AiPrefix, StringComparison.Ordinal))
                {
                    var targetId = backend.Id[TranslationBackend.AiPrefix.Length..];
                    if (aiText is null || !aiText.AvailableAIServiceProviders.Any(target => target.Id == targetId))
                        return TranslationSettingsText.TestUnavailable;
                }

                testToken.ThrowIfCancellationRequested();
                await translator.TranslateAsync(["Hello world"], "de", testToken).ConfigureAwait(false);
                return TranslationSettingsText.TestSucceeded;
            }, testToken).WaitAsync(testToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return TranslationSettingsText.TestTimeout;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Provider exceptions and response bodies can contain credentials: only the
            // machine-readable failure kind reaches the user, never the underlying detail.
            var cause = exception is TranslationRequestException { InnerException: { } inner } ? inner : exception;
            return cause switch
            {
                AiAgentNotStartedException =>
                    TranslationSettingsText.TestAgentStart,
                AiAuthenticationRequiredException =>
                    TranslationSettingsText.TestAuthenticationRequired,
                AiTimedOutException =>
                    TranslationSettingsText.TestTimeout,
                AiTargetUnavailableException =>
                    TranslationSettingsText.TestUnavailable,
                AiEmptyResultException =>
                    TranslationSettingsText.TestEmptyResult,
                AiNetworkUnreachableException =>
                    TranslationSettingsText.TestNetwork,
                AiRateLimitedException =>
                    TranslationSettingsText.TestQuota,
                AiRequestRejectedException =>
                    TranslationSettingsText.TestRejected,
                HttpRequestException
                {
                    StatusCode: HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
                        or HttpStatusCode.Forbidden or HttpStatusCode.UnprocessableEntity
                } => TranslationSettingsText.TestRejected,
                HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests or (HttpStatusCode)456 } =>
                    TranslationSettingsText.TestQuota,
                HttpRequestException { StatusCode: null } => TranslationSettingsText.TestNetwork,
                OperationCanceledException => TranslationSettingsText.TestTimeout,
                _ => TranslationSettingsText.TestFailed
            };
        }
    }
}
