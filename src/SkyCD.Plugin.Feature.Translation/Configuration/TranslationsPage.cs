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

public sealed class TranslationsPage : IPluginConfigurationCapability
{
    private readonly ITranslationProvider text;
    private readonly IArtifactIntelligentService? aiText;

    internal Func<string, string, QuestionButtons, Task>? ShowResultDialogAsync { get; init; }

    public TranslationsPage(ITranslationProvider? translations = null,
        ITranslationRegistry? registry = null, IArtifactIntelligentService? aiText = null)
    {
        text = translations ?? new ScopedTranslationProvider(TranslationSettingsText.Text);
        registry?.RegisterCatalog(TranslationSettingsText.Catalogs);
        this.aiText = aiText;
    }

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new("translations", text.Get(TranslationSettingsText.Title))];

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default) =>
        new TranslationSettingsEditor(text, aiText) { ShowResultDialogAsync = ShowResultDialogAsync }
            .CreatePageAsync(request.CurrentSettings, cancellationToken);

    internal static TranslationBackend FromTarget(IArtificialIntelligenceService target) =>
        TranslationSettingsEditor.FromTarget(target);
}
