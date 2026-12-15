using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Ui;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Services;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Feature.Translation.Configuration;

internal sealed class TranslationsPage
{
    private readonly Func<string, string> getText;
    private readonly IArtifactIntelligentService? aiText;

    internal Func<string, string, QuestionButtons, Task>? ShowResultDialogAsync { get; init; }

    public TranslationsPage(ITranslationService? registry = null, IArtifactIntelligentService? aiText = null)
    {
        getText = registry is null ? key => TranslationSettingsText.Text.Get(key) : registry.Get;
        registry?.RegisterCatalog(TranslationSettingsText.Catalogs);
        this.aiText = aiText;
    }

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new("translations", getText(TranslationSettingsText.Title))];

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default) =>
        new TranslationSettingsEditor(getText, aiText) { ShowResultDialogAsync = ShowResultDialogAsync }
            .CreatePageAsync(request.CurrentSettings, cancellationToken);

    internal static TranslationBackend FromTarget(IArtificialIntelligenceService target) =>
        TranslationSettingsEditor.FromTarget(target);
}
