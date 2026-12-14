using System.Collections.Generic;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.Plugin.Feature.Translation.Provisioning;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.UI.Localization;
using Xunit;

namespace SkyCD.Plugin.Feature.Translation.Tests;

/// <summary>
/// Issue #2562: AI backends keep their provider artwork and a helpful setup line instead of
/// the neutral glyph and the raw "unknown" destination.
/// </summary>
public sealed class AiBackendDisplayTests
{
    [Fact]
    public void FromTargetKeepsProviderArtwork()
    {
        var backend = TranslationsPage.FromTarget(new TestAIService("abc", "Ollama · llama3.2", "http://127.0.0.1:11434")
        {
            Icon = new("llm-backend:ollama")
        });

        Assert.Equal("ai:abc", backend.Id);
        Assert.Equal("Ollama · llama3.2", backend.Name);
        Assert.Equal("llm-backend:ollama", backend.Brand);
        Assert.Null(backend.IconPaths);
        Assert.Null(backend.SetupKey);
        Assert.Equal("http://127.0.0.1:11434", backend.Setup);
    }

    [Fact]
    public void FromTargetKeepsAgentArtwork()
    {
        var backend = TranslationsPage.FromTarget(new TestAIService("node.exe", "Gemini CLI · ACP", "unknown")
        {
            Icon = new(null, ["M0 0h10v10H0z"])
        });

        Assert.Equal("ai:node.exe", backend.Id);
        Assert.Null(backend.Brand);
        Assert.Equal(["M0 0h10v10H0z"], backend.IconPaths);
    }

    [Fact]
    public void UnknownDestinationShowsGuidanceInstead()
    {
        var service = new LocalizationService();
        service.Register(TranslationSettingsText.Namespace, SettingsCatalogTests.RegisteredCatalog().GetCatalog);

        foreach (var destination in new[] { "unknown", "UNKNOWN", "", "  " })
        {
            var key = Assert.IsType<string>(TranslationsPage.FromTarget(
                new TestAIService("agent", "Agent · ACP", destination)).SetupKey);

            Assert.Equal(TranslationSettingsText.AiBackendSetup, key);
            Assert.NotEqual(key, service.ForNamespace(TranslationSettingsText.Namespace).Get(key, CultureInfo.GetCultureInfo("en")));
            Assert.NotEqual(service.ForNamespace(TranslationSettingsText.Namespace).Get(key, CultureInfo.GetCultureInfo("en")),
                service.ForNamespace(TranslationSettingsText.Namespace).Get(key, CultureInfo.GetCultureInfo("lt-LT")));
        }
    }

    [AvaloniaFact]
    public void AgentIconIgnoresUnusablePaths()
    {
        Assert.Null(AgentIcon.TryCreate(null));
        Assert.Null(AgentIcon.TryCreate([]));
        Assert.Null(AgentIcon.TryCreate(["   "]));
        Assert.Null(AgentIcon.TryCreate(["not a path"]));
    }

    [AvaloniaFact]
    public void AgentIconRendersValidPaths()
    {
        var icon = Assert.IsType<Image>(AgentIcon.TryCreate(["M0 0h10v10H0z"]));

        var drawing = Assert.IsType<DrawingImage>(icon.Source);
        Assert.Single(Assert.IsType<DrawingGroup>(drawing.Drawing).Children);
    }

    [Fact]
    public void LlmBackendIconsIgnoreUnknownBrands()
    {
        Assert.Null(LlmBackendIcons.TryCreate(null));
        Assert.Null(LlmBackendIcons.TryCreate(""));
        Assert.Null(LlmBackendIcons.TryCreate("google"));
        Assert.Null(LlmBackendIcons.TryCreate("llm-backend:no-such-provider"));
    }

    [AvaloniaFact]
    public void LlmBackendIconsRenderPackagedProviders()
    {
        var icon = Assert.IsType<Image>(LlmBackendIcons.TryCreate("llm-backend:ollama"));

        Assert.NotNull(icon.Source);
    }
}
