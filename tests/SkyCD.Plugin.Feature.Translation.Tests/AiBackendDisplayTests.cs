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
            Icon = [137, 80, 78, 71]
        });

        Assert.Equal("ai:abc", backend.Id);
        Assert.Equal("Ollama · llama3.2", backend.Name);
        Assert.Equal(new byte[] { 137, 80, 78, 71 }, backend.IconBytes);
        Assert.Null(backend.SetupKey);
        Assert.Equal("http://127.0.0.1:11434", backend.Setup);
    }

    [Fact]
    public void FromTargetKeepsAgentArtwork()
    {
        var backend = TranslationsPage.FromTarget(new TestAIService("node.exe", "Gemini CLI · ACP", "unknown")
        {
            Icon = "<svg><path d=\"M0 0h10v10H0z\" /></svg>"u8.ToArray()
        });

        Assert.Equal("ai:node.exe", backend.Id);
        Assert.Null(backend.Brand);
        Assert.NotEmpty(backend.IconBytes!);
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

    [AvaloniaFact]
    public void ServiceArtworkSupportsPngAndSafeSvg()
    {
        using var resource = SkyCD.Resource.Icons.LlmBackends.BackendIcons.OpenPng("ollama", 16)!;
        using var png = new System.IO.MemoryStream();
        resource.CopyTo(png);
        Assert.IsType<Image>(AgentIcon.TryCreateFromBytes(png.ToArray()));
        Assert.IsType<Image>(AgentIcon.TryCreateFromBytes("<svg><path d='M0 0h10v10H0z'/></svg>"u8.ToArray()));
        Assert.Null(AgentIcon.TryCreateFromBytes("<!DOCTYPE svg [<!ENTITY x SYSTEM 'file:///unused'>]><svg>&x;</svg>"u8.ToArray()));
    }
}
