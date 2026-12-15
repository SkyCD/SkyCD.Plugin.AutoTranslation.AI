using SkyCD.SDK.Services;
using SkyCD.Plugin.AutoTranslation.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.AutoTranslation.DeepL;

internal sealed class DeepLTranslator(ITranslationService translations)
    : AutomaticTranslationProvider(translations, "DeepL", "deepl", "deepl-free", "deepl-pro");
