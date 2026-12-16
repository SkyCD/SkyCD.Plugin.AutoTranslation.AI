[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.AutoTranslation.AI?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.AutoTranslation.AI?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.AI/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.AutoTranslation.AI/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.AI/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.AutoTranslation.AI/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.AI/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# AI Translation

SkyCD plugins that generate text can ask for an automatic translation, for example when
[GenDesc](https://github.com/SkyCD/SkyCD.Plugin.Feature.GenDesc) writes a description in another
language. This plugin connects that request to the AI models you already use: every model you
configure that supports reasoning, a thinking model, becomes a translation choice. The plugin
adds no menus, windows or settings of its own.

## How it works

- The plugin reads the AI model catalog that SkyCD assembles from your AI provider plugins, such
  as [OpenAI-Compatible AI](https://github.com/SkyCD/SkyCD.Plugin.Ai.OpenAiCompatible) and
  [ACP AI Provider](https://github.com/SkyCD/SkyCD.Plugin.Ai.Acp). Configure your models,
  endpoints and keys on those plugins' pages under Options; this plugin has no settings page.
- Only models the provider marks as thinking models (models that work through a question before
  answering) appear as translation methods. The list updates as you add or remove models.
- When a plugin asks for a translation, the plugin sends the text to the model you selected, with
  an instruction to return only the translation. A caller can leave the source language
  unspecified, and then the model detects it.
- The plugin forwards the whole text in one request and applies no length or rate limits; what a
  model can handle depends on your provider. An empty model answer is reported as a failure, and a
  model that was removed or is not a thinking model is rejected.
- You choose the model in the plugin that needs translation. GenDesc, for example, adds an
  **Automatic translator** page under Options where you pick one configured model, and its
  generated descriptions and info files then use it.

If you prefer a dedicated translation service over a general AI model, separate SkyCD plugins
provide [Google Translate](https://translate.google.com), [DeepL](https://www.deepl.com) and
[Microsoft Translator](https://www.microsoft.com/en-us/translator).

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "AI Translation" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.AutoTranslation.AI.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.AI/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the plugin assembly from `lib/net10.0/`
   into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin
   folder**). The package carries no copy of the SkyCD SDK assembly, because SkyCD provides that
   one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.AutoTranslation.AI/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and
  its tests build from the published `SkyCD.SDK` package, so no SkyCD checkout is needed. Restore
  requires access to the SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test: `dotnet build SkyCD.Plugin.AutoTranslation.AI.slnx -c Release` and
  `dotnet test SkyCD.Plugin.AutoTranslation.AI.slnx -c Release --no-build`. The tests use a fake
  AI model catalog, so they need no AI provider and no network access.

This repository previously published its packages as SkyCD.Plugin.Feature.Translation. Those
older packages remain in the release history.

Licensed under [BSD-2-Clause](LICENSE).