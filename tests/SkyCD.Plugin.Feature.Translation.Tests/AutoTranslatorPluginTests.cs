using SkyCD.SDK.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkyCD.SDK.Capabilities.AutoTranslation;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.Feature.Translation.Tests;

public sealed class AutoTranslatorPluginTests
{
    [AvaloniaTheory]
    [InlineData("Google", "google", "google-web")]
    [InlineData("DeepL", "deepl-free", "deepl-pro")]
    [InlineData("Microsoft", "azure")]
    public async Task ProviderOffersItsOwnMethodsAndOptionsPage(string provider, params string[] methodIds)
    {
        var assembly = Assembly.Load($"SkyCD.Plugin.AutoTranslation.{provider}");
        var capability = Assert.Single(assembly.GetTypes(),
            type => !type.IsAbstract && typeof(IAutomaticTranslatorCapability).IsAssignableFrom(type));
        var translations = new TestTranslations();
        var translator = (IAutomaticTranslatorCapability)Activator.CreateInstance(capability, translations)!;
        var settingsConsumer = Assert.IsAssignableFrom<IPluginSettingsConsumer>(translator);
        var options = Assert.IsAssignableFrom<IPluginConfigurationCapability>(translator);
        var page = Assert.Single(options.Configurations);

        Assert.Equal("Auto Translators", page.Group);
        Assert.Equal(translator.Name, page.Title);
        Assert.Equal(methodIds, translator.Methods.Select(method => method.Id));
        Assert.NotEmpty(translator.Icon);
        Assert.NotNull(translations.Catalog?.GetCatalog("en"));

        Dictionary<string, string?> settings = new()
        {
            ["backend"] = methodIds[^1],
            [$"{methodIds[0]}.apiKey"] = "test-key"
        };
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());
        using var draft = await options.CreatePageAsync(new PluginConfigurationRequest
        {
            ConfigurationId = page.ConfigurationId,
            CurrentSettings = settings
        });
        Assert.IsAssignableFrom<Control>(draft.Content);

        var accepted = await draft.AcceptAsync();
        Assert.True(accepted.Success);
        Assert.Equal(methodIds[^1], accepted.Settings["backend"]);
        Assert.Equal("test-key", accepted.Settings[$"{methodIds[0]}.apiKey"]);
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());

        settingsConsumer.ApplySettings(accepted.Settings);
        Assert.Contains(methodIds[0], translator.GetConfiguredMethodIds());

        settingsConsumer.ApplySettings(new Dictionary<string, string?>());
        Assert.DoesNotContain(methodIds[0], translator.GetConfiguredMethodIds());
    }

    private sealed class TestTranslations : ITranslationService
    {
        public IReadOnlyList<ConfiguredAutomaticTranslator> ConfiguredAutomaticTranslators => [];
        public EmbeddedTranslationCatalog? Catalog { get; private set; }
        public void RegisterCatalog(EmbeddedTranslationCatalog catalog) => Catalog = catalog;
        public Task<string> DoAutomaticTranslatationAsync(string serviceId, string text, string? langFrom, string langTo,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
