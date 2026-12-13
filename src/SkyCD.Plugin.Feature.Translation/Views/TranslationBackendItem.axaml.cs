using System;
using Avalonia.Controls;
using Avalonia.Layout;
using IconPacks.Avalonia;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.UI.Icons;
using SkyCD.UI.Localization;

namespace SkyCD.Plugin.Feature.Translation.Views;

internal sealed partial class TranslationBackendItem : UserControl
{
    private IDisposable? nameBinding;

    public TranslationBackendItem() => InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        nameBinding?.Dispose();
        nameBinding = null;
        if (DataContext is not TranslationBackend backend)
        {
            Icon.Content = null;
            BackendName.Text = null;
            return;
        }

        Icon.Content = ProviderBrandIcons.TryCreate(backend.Brand) is not null
            ? new ProviderBrandIcon { Brand = backend.Brand }
            : LlmBackendIcons.TryCreate(backend.Brand)
                ?? AgentIcon.TryCreate(backend.IconPaths)
                ?? new PackIconControl { Kind = backend.Icon, VerticalAlignment = VerticalAlignment.Center };
        BackendName.Text = backend.Name;
        if (backend.NameKey is { } nameKey)
            nameBinding = BackendName.Bind(TextBlock.TextProperty,
                TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, nameKey));
    }
}
