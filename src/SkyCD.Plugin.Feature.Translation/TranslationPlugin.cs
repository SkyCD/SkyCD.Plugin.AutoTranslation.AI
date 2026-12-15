extern alias LegacyTranslationContracts;

using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Provisioning;
using SkyCD.Plugin.Feature.Translation.Translation;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Services;
using LegacyTranslator = LegacyTranslationContracts::SkyCD.Plugin.Feature.Translation.Contracts.ITranslator;

namespace SkyCD.Plugin.Feature.Translation;

public sealed class TranslationPlugin : IPluginSettingsConsumer, ITranslator, LegacyTranslator
{
    private readonly TranslationClient client;
    private volatile IReadOnlyDictionary<string, string?> settings = new Dictionary<string, string?>();

    public TranslationPlugin(IArtifactIntelligentService? aiText = null) : this(new TranslationClient(aiText)) { }

    internal TranslationPlugin(HttpClient client, IArtifactIntelligentService? aiText = null)
        : this(new TranslationClient(aiText, client)) { }

    private TranslationPlugin(TranslationClient client) => this.client = client;

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = new Dictionary<string, string?>(settings, System.StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> values, string language,
        CancellationToken cancellationToken) =>
        client.TranslateAsync(settings, values, null, language, cancellationToken);
}
