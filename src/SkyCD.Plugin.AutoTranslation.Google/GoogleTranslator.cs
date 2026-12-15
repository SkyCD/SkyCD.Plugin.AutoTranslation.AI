using SkyCD.SDK.Services;
using SkyCD.Plugin.AutoTranslation.Configuration;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.AutoTranslation.Google;

internal sealed class GoogleTranslator(ITranslationService translations)
    : AutomaticTranslationProvider(translations, "Google Translate", "google", "google", "google-web");
