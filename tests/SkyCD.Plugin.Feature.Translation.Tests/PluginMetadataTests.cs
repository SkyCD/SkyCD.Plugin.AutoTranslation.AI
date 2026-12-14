using System.IO;
using System.Reflection;
using SkyCD.Plugin.Feature.Translation;
using SkyCD.SDK.Attributes;
using SkyCD.Plugin.Feature.Translation.Provisioning;
using Xunit;

namespace SkyCD.Plugin.Feature.Translation.Tests;

public sealed class PluginMetadataTests
{
    [Fact]
    public void RegistersTheStableTranslationProviderId()
    {
        var assembly = typeof(TranslationPlugin).Assembly;

        var id = assembly.GetCustomAttribute<PluginIdAttribute>();

        Assert.NotNull(id);
        Assert.Equal(ITranslator.ProviderId, id.Id);
    }

    [Fact]
    public void ExposesMergedContractsAndKeepsTheHostTranslatorIdentity()
    {
        var plugin = new TranslationPlugin();
        var assembly = typeof(TranslationPlugin).Assembly;

        Assert.Same(assembly, typeof(ITranslator).Assembly);
        Assert.Same(assembly, typeof(ITranslationConsumer).Assembly);
        Assert.IsAssignableFrom<ITranslator>(plugin);
        Assert.IsAssignableFrom<SkyCD.Plugin.Feature.Translation.Contracts.ITranslator>(plugin);
    }

    [Fact]
    public void EmbedsTheMarketplaceIcon()
    {
        using var icon = typeof(TranslationPlugin).Assembly.GetManifestResourceStream("SkyCD.Plugin.Icon.ico");

        Assert.NotNull(icon);
        Assert.True(icon.Length > 0);
    }
}
