# SkyCD.Plugin.Feature.Translation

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
come from the host's configured AI services.

## Build

The plugin uses the host-supplied `SkyCD.UI` assembly, so a SkyCD checkout must be available
at `.host/SkyCD` or through the `SkyCDHostRoot` MSBuild property. Install the .NET 10 SDK and
configure the SkyCD GitHub Packages source with a credential that has
`read:packages` access.

```sh
git clone https://github.com/SkyCD/SkyCD .host/SkyCD
dotnet restore src/SkyCD.Plugin.AutoTranslation.Google --locked-mode
dotnet pack src/SkyCD.Plugin.AutoTranslation.Google -c Release --no-restore
```

## Standalone tests

~~~sh
dotnet test tests/SkyCD.Plugin.Feature.Translation.Tests/SkyCD.Plugin.Feature.Translation.Tests.csproj -c Release
~~~

## Releases

The three provider projects use a shared release version. A matching version tag on main builds,
verifies, and publishes all three packages. Tags from earlier releases of the combined plugin
remain available in this repository.
