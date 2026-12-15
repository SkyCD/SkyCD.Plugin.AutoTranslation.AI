using System;
using System.Collections.Generic;
using System.Globalization;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.UI.Localization;
using Xunit;

namespace SkyCD.Plugin.Feature.Translation.Tests;

public sealed class TranslationsPageTests
{
    [Fact]
    public void TranslationsPage_ProvidesSettingsTextForBothApplicationLanguages()
    {
        var service = new LocalizationService();
        service.Register(TranslationSettingsText.Namespace, SettingsCatalogTests.RegisteredCatalog().GetCatalog);

        var english = CultureInfo.GetCultureInfo("en");
        var lithuanian = CultureInfo.GetCultureInfo("lt-LT");
        Assert.Equal("Translations", service.ForNamespace(TranslationSettingsText.Namespace).Get(TranslationSettingsText.Title, english));
        Assert.Equal("Vertimai", service.ForNamespace(TranslationSettingsText.Namespace).Get(TranslationSettingsText.Title, lithuanian));
        Assert.Equal("Teikėjas", service.ForNamespace(TranslationSettingsText.Namespace).Get(TranslationSettingsText.Provider, lithuanian));
        Assert.Equal("API raktas", service.ForNamespace(TranslationSettingsText.Namespace).Get(TranslationSettingsText.ApiKey, lithuanian));
        Assert.Equal("Regionas", service.ForNamespace(TranslationSettingsText.Namespace).Get(TranslationSettingsText.Region, lithuanian));
        foreach (var backend in TranslationBackend.All)
        {
            var key = Assert.IsType<string>(backend.SetupKey);
            Assert.NotEqual(key, service.ForNamespace(TranslationSettingsText.Namespace).Get(key, english));
            Assert.NotEqual(service.ForNamespace(TranslationSettingsText.Namespace).Get(key, english), service.ForNamespace(TranslationSettingsText.Namespace).Get(key, lithuanian));
        }
    }

    [Theory]
    [InlineData("google", "https://console.cloud.google.com/apis/credentials")]
    [InlineData("deepl-free", "https://www.deepl.com/en/your-account/keys")]
    [InlineData("deepl-pro", "https://www.deepl.com/en/your-account/keys")]
    [InlineData("azure", "https://portal.azure.com/#create/Microsoft.CognitiveServicesTextTranslation")]
    public void SetupLinksPointAtOfficialCredentialPages(string backendId, string expectedUrl)
    {
        var backend = Assert.Single(TranslationBackend.All, candidate => candidate.Id == backendId);

        Assert.Equal(expectedUrl, backend.SetupUrl);
        Assert.True(Uri.TryCreate(backend.SetupUrl, UriKind.Absolute, out var uri));
        Assert.Equal(Uri.UriSchemeHttps, uri!.Scheme);
    }

    [Theory]
    [InlineData("google", "billing")]
    [InlineData("deepl-free", "Free plan")]
    [InlineData("deepl-pro", "paid plan")]
    [InlineData("azure", "region")]
    public void SetupTextExplainsProviderRequirements(string backendId, string expectedText)
    {
        var service = new LocalizationService();
        service.Register(TranslationSettingsText.Namespace, SettingsCatalogTests.RegisteredCatalog().GetCatalog);
        var backend = Assert.Single(TranslationBackend.All, candidate => candidate.Id == backendId);

        Assert.Contains(expectedText, service.ForNamespace(TranslationSettingsText.Namespace).Get(Assert.IsType<string>(backend.SetupKey),
            CultureInfo.GetCultureInfo("en")), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ai:provider/model")]
    [InlineData("google-web")]
    public void KeylessBackendHasSetupTextButNoLinkOrKey(string backendId)
    {
        var service = new LocalizationService();
        service.Register(TranslationSettingsText.Namespace, SettingsCatalogTests.RegisteredCatalog().GetCatalog);
        var backend = TranslationBackend.FromSettings(new Dictionary<string, string?>
        {
            ["backend"] = backendId
        });

        Assert.Null(backend.ApiKeySetting);
        Assert.Null(backend.SetupUrl);
        Assert.Null(backend.SetupLinkKey);
        var setupKey = Assert.IsType<string>(backend.SetupKey);
        Assert.NotEqual(setupKey, service.ForNamespace(TranslationSettingsText.Namespace).Get(setupKey, CultureInfo.GetCultureInfo("en")));
    }
}
