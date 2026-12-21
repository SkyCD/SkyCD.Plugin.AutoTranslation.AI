using SkyCD.Plugin.AutoTranslation.AI.Exceptions;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using SkyCD.SDK.ArtificialIntelligence.Exceptions;
using SkyCD.SDK.Localization.AutomaticTranslation;
using SkyCD.SDK.ArtificialIntelligence;

namespace SkyCD.Plugin.AutoTranslation.AI;

/// <summary>Exposes configured AI thinking models as automatic translation methods.</summary>
public sealed class AiTranslator(IArtifactIntelligentService aiServices) : IAutomaticTranslatorCapability
{
    public string Name => "AI Translation";

    public byte[] Icon => """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="M12 2l2.8 7.2L22 12l-7.2 2.8L12 22l-2.8-7.2L2 12l7.2-2.8Z"/></svg>
        """u8.ToArray();

    public IReadOnlyList<AutomaticTranslationMethod> Methods => aiServices.AvailableServices
        .Where(entry => entry.Value.IsThinking == true)
        .Select(entry => new AutomaticTranslationMethod(entry.Key, entry.Value.Name))
        .ToArray();

    public IReadOnlyList<string> ConfiguredMethodIds => Methods.Select(method => method.Id).ToArray();

    public async Task<string> TranslateAsync(string methodId, string text, string? langFrom, string langTo,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!aiServices.AvailableServices.TryGetValue(methodId, out var model) || model.IsThinking != true)
        {
            throw new AiTargetUnavailableException();
        }

        var target = CultureInfo.GetCultureInfo(langTo).EnglishName;
        var source = langFrom is null ? "Detect the source language." :
            $"The source language is {CultureInfo.GetCultureInfo(langFrom).EnglishName}.";
        var instructions = $"Translate the supplied plain text to {target}. {source} Return only the translation.";
        var result = await aiServices.AskAsync(methodId, text, instructions, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(result.Text) ? throw new AiEmptyResultException() : result.Text;
    }
}
