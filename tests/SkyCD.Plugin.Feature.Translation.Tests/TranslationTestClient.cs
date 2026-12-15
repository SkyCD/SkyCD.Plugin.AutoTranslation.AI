using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Translation;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.Translation;

internal sealed class TranslationTestClient
{
    private readonly TranslationClient client;
    private volatile IReadOnlyDictionary<string, string?> settings = new Dictionary<string, string?>();

    public TranslationTestClient(IArtifactIntelligentService? aiText = null) : this(new TranslationClient(aiText)) { }

    internal TranslationTestClient(HttpClient client, IArtifactIntelligentService? aiText = null)
        : this(new TranslationClient(aiText, client)) { }

    private TranslationTestClient(TranslationClient client) => this.client = client;

    public void ApplySettings(IReadOnlyDictionary<string, string?> settings) =>
        this.settings = new Dictionary<string, string?>(settings, System.StringComparer.OrdinalIgnoreCase);

    public Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> values, string language,
        CancellationToken cancellationToken) =>
        client.TranslateAsync(settings, values, null, language, cancellationToken);
}
