using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using IconPacks.Avalonia.Lucide;
using SkyCD.Plugin.Feature.Translation.Views;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Ui;
using SkyCD.SDK.Localization;
using SkyCD.UI.Localization;
using SkyCD.UI.Dialogs;

namespace SkyCD.Plugin.Feature.Translation.Configuration;

public sealed class TranslationsPage : IPluginConfigurationCapability, IAIServiceConsumer
{
    private readonly ITranslationProvider text;
    internal Func<string, string, QuestionButtons, Task>? ShowResultDialogAsync { get; init; }

    public TranslationsPage(ITranslationProvider? translations = null,
        ITranslationRegistry? registry = null)
    {
        text = translations ?? new ScopedTranslationProvider(TranslationSettingsText.Text);
        registry?.RegisterCatalog(Catalogs);
    }


    private IArtifactIntelligentServicesProvider? aiText;

    public void InitializeAIServices(IArtifactIntelligentServicesProvider api) => aiText = api;

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new("translations", text.Get(TranslationSettingsText.Title))];

    private static readonly EmbeddedTranslationCatalog Catalogs =
        new(typeof(TranslationsPage).Assembly, "SkyCD.Plugin.Feature.Translation.Translations.");

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = new Dictionary<string, string?>(request.CurrentSettings, StringComparer.OrdinalIgnoreCase);
        var selected = TranslationBackend.FromSettings(settings);
        Action? saveFields = null;
        return Task.FromResult(new PluginConfigurationPage(() =>
        {
            var backends = TranslationBackend.All.Concat(
                (aiText?.AvailableAIServiceProviders ?? []).Select(FromTarget)).ToList();
            var available = backends.Find(backend => backend.Id == selected.Id);
            if (available is null)
            {
                backends.Add(selected);
            }
            else
            {
                selected = available;
            }

            var panel = new TranslationSettingsView();
            var picker = panel.ProviderPicker;
            picker.ItemsSource = backends;
            picker.SelectedItem = selected;
            var details = panel.Details;
            var setupLinkText = panel.SetupLinkText;
            var setupLink = panel.SetupLink;
            var key = panel.ApiKey;
            var region = panel.Region;
            region.Text = settings.GetValueOrDefault(TranslationBackend.RegionSetting);
            var test = panel.TranslationTestButton;
            var status = panel.Status;
            var spinner = (Arc)panel.Resources["TestSpinner"]!;
            var spinnerAngle = (RotateTransform)spinner.RenderTransform!;
            IDisposable? testContentBinding = null;
            IDisposable? testNameBinding = null;
            void BindTestContent(string key)
            {
                testContentBinding?.Dispose();
                testContentBinding = test.Bind(ContentControl.ContentProperty,
                    TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, key));
            }

            void BindTestName(string key)
            {
                testNameBinding?.Dispose();
                testNameBinding = test.Bind(AutomationProperties.NameProperty,
                    TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, key));
            }

            BindTestContent(TranslationSettingsText.TestProvider);
            BindTestName(TranslationSettingsText.TestProvider);
            var spinnerTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            spinnerTimer.Tick += (_, _) => spinnerAngle.Angle = (spinnerAngle.Angle + 30) % 360;
            IDisposable? statusBinding = null;
            IDisposable? detailsBinding = null;
            IDisposable? setupLinkBinding = null;
            IDisposable? setupLinkNameBinding = null;
            CancellationTokenSource? activeTest = null;
            var pageClosed = false;

            void ShowStatus(string? textKey)
            {
                statusBinding?.Dispose();
                status.IsVisible = textKey is not null;
                statusBinding = textKey is null ? null :
                    status.Bind(TextBlock.TextProperty, TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, textKey));
            }

            void SetTesting(bool testing)
            {
                test.IsEnabled = picker.IsEnabled = key.IsEnabled = region.IsEnabled = !testing;
                spinnerTimer.Stop();
                if (testing)
                {
                    testContentBinding?.Dispose();
                    testContentBinding = null;
                    test.Content = spinner;
                    BindTestName(TranslationSettingsText.TestRunning);
                    spinnerTimer.Start();
                    return;
                }

                test.Content = null;
                BindTestContent(TranslationSettingsText.TestProvider);
                BindTestName(TranslationSettingsText.TestProvider);
            }

            async Task ShowResultAsync(string resultKey)
            {
                ShowStatus(null);
                if (ShowResultDialogAsync is null && TopLevel.GetTopLevel(test) is not Window { IsVisible: true })
                {
                    ShowStatus(resultKey);
                    return;
                }

                try
                {
                    var title = text.Get(TranslationSettingsText.TestResultTitle);
                    var message = text.Get(resultKey);
                    if (ShowResultDialogAsync is { } showResult)
                    {
                        await showResult(title, message, QuestionButtons.Ok);
                    }
                    else
                    {
                        await QuestionDialog.AskAsync(title, message, QuestionButtons.Ok, icon: QuestionIcon.Information);
                    }
                }
                catch (Exception)
                {
                    // A host that cannot show the dialog still gets the inline message.
                    ShowStatus(resultKey);
                }
            }

            void UpdateFields()
            {
                detailsBinding?.Dispose();
                detailsBinding = null;
                details.Text = selected.Setup;
                if (selected.SetupKey is { } setupKey)
                    detailsBinding = details.Bind(TextBlock.TextProperty, TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, setupKey));
                details.IsVisible = selected.SetupKey is not null || !string.IsNullOrWhiteSpace(selected.Setup);

                setupLinkBinding?.Dispose();
                setupLinkBinding = null;
                setupLinkNameBinding?.Dispose();
                setupLinkNameBinding = null;
                setupLink.NavigateUri = selected.SetupUrl is { } setupUrl ? new Uri(setupUrl) : null;
                setupLink.IsVisible = selected.SetupLinkKey is not null;
                if (selected.SetupLinkKey is { } setupLinkKey)
                {
                    setupLinkBinding = setupLinkText.Bind(TextBlock.TextProperty,
                        TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, setupLinkKey));
                    setupLinkNameBinding = setupLink.Bind(AutomationProperties.NameProperty,
                        TranslateExtension.CreateBinding(TranslationSettingsText.Namespace, setupLinkKey));
                }
                else
                {
                    setupLinkText.Text = null;
                    AutomationProperties.SetName(setupLink, null);
                }

                key.IsVisible = selected.ApiKeySetting is not null;
                test.VerticalAlignment = key.IsVisible ? VerticalAlignment.Bottom : VerticalAlignment.Center;
                key.Text = selected.ApiKeySetting is { } setting ? settings.GetValueOrDefault(setting) : null;
                region.IsVisible = selected.Id == "azure";
            }

            void SaveFields()
            {
                if (selected.ApiKeySetting is { } setting)
                {
                    settings[setting] = key.Text?.Trim();
                }

                if (selected.Id == "azure")
                {
                    settings[TranslationBackend.RegionSetting] = region.Text?.Trim();
                }
            }

            picker.SelectionChanged += (_, _) =>
            {
                if (picker.SelectedItem is TranslationBackend backend)
                {
                    ShowStatus(null);
                    SaveFields();
                    selected = backend;
                    UpdateFields();
                }
            };

            key.PropertyChanged += (_, args) =>
            {
                if (args.Property == TextBox.TextProperty && activeTest is null)
                    ShowStatus(null);
            };
            region.PropertyChanged += (_, args) =>
            {
                if (args.Property == TextBox.TextProperty && activeTest is null)
                    ShowStatus(null);
            };
            test.Click += async (_, _) =>
            {
                if (activeTest is not null) return;

                SaveFields();
                var snapshot = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase)
                {
                    [TranslationBackend.Setting] = selected.Id
                };
                using var lifetime = new CancellationTokenSource();
                activeTest = lifetime;
                SetTesting(true);
                ShowStatus(null);
                string? resultKey = null;
                try
                {
                    resultKey = await TranslationProviderTest.RunAsync(snapshot, aiText, lifetime.Token);
                }
                catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
                {
                }
                finally
                {
                    activeTest = null;
                    SetTesting(false);
                }

                if (resultKey is not null && !lifetime.IsCancellationRequested && !pageClosed)
                    await ShowResultAsync(resultKey);
            };

            UpdateFields();
            saveFields = SaveFields;
            panel.DetachedFromVisualTree += (_, _) =>
            {
                pageClosed = true;
                spinnerTimer.Stop();
                activeTest?.Cancel();
            };
            return panel;
        }, token =>
        {
            token.ThrowIfCancellationRequested();
            saveFields?.Invoke();
            settings[TranslationBackend.Setting] = selected.Id;
            return Task.FromResult(new PluginConfigurationResult
            {
                Success = true,
                Settings = new Dictionary<string, string?>(settings, StringComparer.OrdinalIgnoreCase)
            });
        }));
    }

    internal static TranslationBackend FromTarget(IAIService target) =>
        new(TranslationBackend.AiPrefix + target.Id, target.Name,
            PackIconLucideKind.Bot, target.ProcessingDestination,
            SetupKey: IsUnknownDestination(target.ProcessingDestination)
                ? TranslationSettingsText.AiBackendSetup
                : null,
            Brand: target.Icon?.ArtworkKey, IconPaths: target.Icon?.MonochromePaths);

    private static bool IsUnknownDestination(string? destination) =>
        string.IsNullOrWhiteSpace(destination) ||
        string.Equals(destination, "unknown", StringComparison.OrdinalIgnoreCase);
}
