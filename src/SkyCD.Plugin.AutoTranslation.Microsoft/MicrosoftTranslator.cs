using SkyCD.SDK.Services;
using SkyCD.Plugin.AutoTranslation.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.AutoTranslation.Microsoft;

internal sealed class MicrosoftTranslator(ITranslationService translations)
    : AutomaticTranslationProvider(translations, "Microsoft Translator", "microsoft", "azure");
