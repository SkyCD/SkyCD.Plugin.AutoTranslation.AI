using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkyCD.Plugin.Feature.Translation.Configuration;
using SkyCD.SDK.Capabilities.ArtificialIntelligence;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Ui;
using SkyCD.SDK.Localization;
using SkyCD.Plugin.Feature.Translation.Provisioning;
using SkyCD.UI.Localization;
using Xunit;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.Translation.Tests;

public sealed class TranslationOptionsTests
{
    [AvaloniaFact]
    public void TestShowsSpinnerUntilTheResultDialogAppears()
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ai = new FakeAi(_ => completion.Task);
        var dialogs = new RecordingDialogApi();
        using var host = ShowPage(ai, dialogs);
        var button = host.Button;

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        PumpUntil(() => ai.CallCount > 0, "the provider test never started");
        var calls = ai.CallCount;

        Assert.IsType<Arc>(button.Content);
        Assert.False(button.IsEnabled);
        Assert.Equal(TranslationSettingsText.Text.Get(TranslationSettingsText.TestRunning),
            AutomationProperties.GetName(button));

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(calls, ai.CallCount);

        completion.SetResult("Hallo Welt");
        PumpUntil(() => dialogs.Questions.Count > 0, "the result dialog never appeared");

        var question = Assert.Single(dialogs.Questions);
        Assert.Equal(TranslationSettingsText.Text.Get(TranslationSettingsText.TestResultTitle), question.Title);
        Assert.Equal(TranslationSettingsText.Text.Get(TranslationSettingsText.TestSucceeded), question.Question);
        Assert.Equal(QuestionButtons.Ok, question.Buttons);
        PumpUntil(() => button.Content is not Arc && button.IsEnabled, "the test button was not restored");
    }

    [AvaloniaFact]
    public void FailedTestReportsAnActionableDialog()
    {
        var ai = new FakeAi(_ => throw new InvalidOperationException("provider failed"));
        var dialogs = new RecordingDialogApi();
        using var host = ShowPage(ai, dialogs);
        var button = host.Button;

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        PumpUntil(() => dialogs.Questions.Count > 0, "the failure dialog never appeared");

        var question = Assert.Single(dialogs.Questions);
        Assert.Equal(TranslationSettingsText.Text.Get(TranslationSettingsText.TestResultTitle), question.Title);
        Assert.Equal(TranslationSettingsText.Text.Get(TranslationSettingsText.TestFailed), question.Question);
        PumpUntil(() => button.Content is not Arc && button.IsEnabled, "the test button was not restored");
    }

    [AvaloniaFact]
    public void ClosingThePageCancelsTheTestWithoutShowingAResult()
    {
        var ai = new FakeAi(async token =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return "never";
        });
        var dialogs = new RecordingDialogApi();
        var host = ShowPage(ai, dialogs);
        var button = host.Button;

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        PumpUntil(() => ai.CallCount > 0, "the provider test never started");
        Assert.IsType<Arc>(button.Content);

        host.Dispose();
        PumpUntil(() => button.Content is not Arc && button.IsEnabled, "the test button was not restored");
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(dialogs.Questions);
    }

    private static PageHost ShowPage(FakeAi ai, RecordingDialogApi dialogs)
    {
        var page = new TranslationsPage(aiText: ai) { ShowResultDialogAsync = dialogs.ShowAsync };
        LocalizationService.Current.Register(TranslationSettingsText.Namespace, SettingsCatalogTests.RegisteredCatalog().GetCatalog);
        using var configuration = page.CreatePageAsync(new PluginConfigurationRequest
        {
            ConfigurationId = "translations",
            CurrentSettings = new Dictionary<string, string?> { ["backend"] = "ai:fake" }
        }).GetAwaiter().GetResult();
        var content = Assert.IsAssignableFrom<Control>(configuration.Content);
        var window = new Window { Content = content, Width = 520, Height = 360 };
        window.Show();
        window.UpdateLayout();
        var button = Assert.Single(content.GetVisualDescendants().OfType<Button>(),
            candidate => candidate.Name == "TranslationTestButton");
        return new PageHost(window, button);
    }

    private sealed class PageHost(Window window, Button button) : IDisposable
    {
        public Button Button { get; } = button;

        public void Dispose() => window.Close();
    }

    private static void PumpUntil(Func<bool> condition, string message)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                Assert.Fail(message);
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Dispatcher.UIThread.RunJobs();
    }

    private sealed class FakeAi(Func<CancellationToken, Task<string>> generate) : IArtifactIntelligentService
    {
        private int callCount;

        public int CallCount => Volatile.Read(ref callCount);

        public IReadOnlyDictionary<string, IArtificialIntelligenceService> AvailableServices =>
            new Dictionary<string, IArtificialIntelligenceService> { ["fake"] = new TestAIService("fake", "Fake target", "Local", GenerateAsync) };

        public async Task<AIResponse> AskAsync(string aiServiceId, string text, string? instructions = null,
            AttachedFile[]? files = null, CancellationToken cancellationToken = default)
        {
            Assert.Equal("fake", aiServiceId);
            return new AIResponse(await GenerateAsync(text, instructions, cancellationToken));
        }

        private async Task<string> GenerateAsync(string input, string? instructions, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref callCount);
            return await generate(cancellationToken);
        }
    }

    private sealed class RecordingDialogApi
    {
        public List<(string Title, string Question, QuestionButtons Buttons)> Questions { get; } = new();

        public Task ShowAsync(string title, string question, QuestionButtons buttons)
        {
            Questions.Add((title, question, buttons));
            return Task.CompletedTask;
        }
    }

}
