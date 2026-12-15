# SkyCD.Plugin.AutoTranslation.AI

Makes configured AI thinking models available as automatic translators in SkyCD. Configure
your models in their AI provider's settings, then choose a model in the translation settings
of GenDesc or another plugin that uses automatic translation.

This plugin has no Options page. It uses SkyCD's AI service catalog and reflects changes to
the available thinking models as you configure them.

This repository previously published SkyCD.Plugin.Feature.Translation. Its older packages
remain in the release history. Google, DeepL, and Microsoft Translator have their own plugins.

## Build and test

```sh
dotnet restore SkyCD.Plugin.AutoTranslation.AI.slnx --locked-mode
dotnet test SkyCD.Plugin.AutoTranslation.AI.slnx --configuration Release --no-restore
```
