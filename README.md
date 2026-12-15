# SkyCD.Plugin.Feature.Translation

Adds the **Translations** provider to SkyCD 3.0. GenDesc uses it to translate generated
descriptions, and the plugin contributes the **Translations** page to **Options → Plugins**.

Install **Translation** from **Options → Plugins → Browse** and restart SkyCD.

## Automatic translator packages

The provider projects build independently. Each provider contributes its own page under **Options → Auto Translators**.

| Package | Methods |
| --- | --- |
| `SkyCD.Plugin.AutoTranslation.Google` | Google Cloud Translation and the unofficial keyless Google Translate endpoint |
| `SkyCD.Plugin.AutoTranslation.DeepL` | DeepL API Free and Pro |
| `SkyCD.Plugin.AutoTranslation.Microsoft` | Microsoft Translator |

From a checkout with the matching SkyCD host and SDK package available, build a provider package with
`dotnet pack src/SkyCD.Plugin.AutoTranslation.Google -c Release`. Substitute the desired provider project name.

Translation consumers choose a configured method in their own Options page. Thinking-capable AI models
come from the host's configured AI services. The legacy Translation package remains available for older
consumers and existing settings.

## Build

The plugin uses the host-supplied `SkyCD.UI` assembly, so a SkyCD checkout must be available
at `.host/SkyCD` or through the `SkyCDHostRoot` MSBuild property. Install the .NET 10 SDK and
configure the SkyCD GitHub Packages source with a credential that has
`read:packages` access.

```sh
git clone https://github.com/SkyCD/SkyCD .host/SkyCD
dotnet restore src/SkyCD.Plugin.Feature.Translation/SkyCD.Plugin.Feature.Translation.csproj --locked-mode
dotnet pack src/SkyCD.Plugin.Feature.Translation/SkyCD.Plugin.Feature.Translation.csproj -c Release --no-restore
```

## Standalone tests

~~~sh
dotnet test tests/SkyCD.Plugin.Feature.Translation.Tests/SkyCD.Plugin.Feature.Translation.Tests.csproj -c Release
~~~

## Host integration tests

The **SkyCD host integration** workflow runs on pull requests and can also be started from the
Actions tab. It builds this checkout and runs the corresponding SkyCD host tests.

To run locally, check out SkyCD beside this repository. From this repository:

```sh
pwsh -File ../SkyCD/tools/scripts/ci/test-standalone-plugin.ps1 -PluginProject src/SkyCD.Plugin.Feature.Translation/SkyCD.Plugin.Feature.Translation.csproj
```

## Releases

The Translation package includes the public provisioning interfaces. The plugin also implements
the legacy translator interface supplied by SkyCD so existing GenDesc consumers continue to work.

After a version bump merges, tag the commit with the package version prefixed by `v`. GitHub
Actions publishes the Translation package to GitHub Packages and attaches it to the GitHub
Release. The Pages workflow regenerates the marketplace manifest and NuGet feed.

[Marketplace manifest](https://skycd.github.io/SkyCD.Plugin.Feature.Translation/plugins.json) · [NuGet service index](https://skycd.github.io/SkyCD.Plugin.Feature.Translation/index.json)
