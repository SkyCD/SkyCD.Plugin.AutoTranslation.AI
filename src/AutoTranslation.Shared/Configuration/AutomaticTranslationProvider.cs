using SkyCD.SDK.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.Plugin.Feature.Translation.Translation;
using SkyCD.Resource.Icons.Lobe;
using SkyCD.SDK.Capabilities.AutoTranslation;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.AutoTranslation.Configuration;

internal abstract class AutomaticTranslationProvider : IAutomaticTranslatorCapability, IPluginConfigurationCapability
{
    private readonly ITranslationService translations;
    private readonly TranslationSettingsEditor editor;
    private readonly TranslationClient client = new();
    private readonly IReadOnlyList<TranslationBackend> backends;

    protected AutomaticTranslationProvider(ITranslationService translations, string name, string brand,
        params string[] methodIds)
    {
        this.translations = translations;
        translations.RegisterCatalog(TranslationSettingsText.Catalogs);
        editor = new TranslationSettingsEditor(translations.Get);
        Name = name;
        Icon = LoadIcon(brand);
        backends = methodIds.Select(id => TranslationBackend.All.Single(backend => backend.Id == id)).ToArray();
        Methods = backends.Select(backend => new AutomaticTranslationMethod(backend.Id, backend.Name)).ToArray();
    }

    public string Name { get; }
    public byte[] Icon { get; }
    public IReadOnlyList<AutomaticTranslationMethod> Methods { get; }

    public IReadOnlyList<string> GetConfiguredMethodIds(IReadOnlyDictionary<string, string?> settings) =>
        backends.Where(backend => backend.ApiKeySetting is not { } key ||
                !string.IsNullOrWhiteSpace(settings.GetValueOrDefault(key)))
            .Select(backend => backend.Id).ToArray();

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations
    {
        get
        {
            const string groupKey = "window.options.auto_translators";
            var group = translations.Get(groupKey);
            return [new("auto-translator", Name, group == groupKey ? "Auto Translators" : group)];
        }
    }

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default) =>
        editor.CreatePageAsync(request.CurrentSettings, cancellationToken, backends);

    public async Task<PluginConfigurationPage?> GetFormFieldsAsync(string methodId,
        IReadOnlyDictionary<string, string?> settings, CancellationToken cancellationToken = default) =>
        await editor.CreatePageAsync(settings, cancellationToken, [GetBackend(methodId)], showPicker: false)
            .ConfigureAwait(false);

    public async Task<string> TranslateAsync(string methodId, IReadOnlyDictionary<string, string?> settings,
        string text, string? langFrom, string langTo, CancellationToken cancellationToken = default)
    {
        var backend = GetBackend(methodId);
        var scopedSettings = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase)
        {
            [TranslationBackend.Setting] = backend.Id
        };
        var results = await client.TranslateAsync(scopedSettings, [text], langFrom, langTo, cancellationToken)
            .ConfigureAwait(false);
        return results[0];
    }

    private TranslationBackend GetBackend(string methodId) => backends.FirstOrDefault(backend => backend.Id == methodId)
        ?? throw new ArgumentOutOfRangeException(nameof(methodId), methodId, "Unknown translation method.");

    private static byte[] LoadIcon(string brand)
    {
        using var stream = LobeIcons.Open($"svg/{brand}.svg");
        if (stream is null)
        {
            return [];
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
