using Avalonia;
using Avalonia.Headless;
using GenieSoft.Client;

[assembly: AvaloniaTestApplication(typeof(GenieSoft.Client.Tests.TestAppBuilder))]
[assembly: Avalonia.Headless.AvaloniaTestIsolation(Avalonia.Headless.AvaloniaTestIsolationLevel.PerAssembly)]
[assembly: Xunit.AssemblyFixture(typeof(GenieSoft.Client.Tests.ApplicationAvaloniaDemarree))]

namespace GenieSoft.Client.Tests;

public static class TestAppBuilder
{
    // UseHeadlessDrawing = false + UseSkia : indispensable pour que
    // CaptureRenderedFrame produise une vraie image plutôt qu'un cadre vide.
    public static AppBuilder BuildAvaloniaApp() => AppBuilder
        .Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

/// <summary>
/// Démarre l'application Avalonia partagée avant le premier test. Avalonia 12 prend pour thread UI celui qui crée le premier
/// dispatcher, et la session partagée ne le remet pas à zéro : un <c>[Fact]</c> ordinaire qui touchait Avalonia sur un autre thread
/// avant le premier <c>[AvaloniaFact]</c> empêchait l'application de démarrer, et les 570 <c>[AvaloniaFact]</c> échouaient
/// (« a different thread owns it », RAPPORT.md §238).
/// </summary>
public sealed class ApplicationAvaloniaDemarree : Xunit.IAsyncLifetime
{
    public async ValueTask InitializeAsync() =>
        await HeadlessUnitTestSession.GetOrStartForAssembly(typeof(TestAppBuilder).Assembly).Dispatch(() => { }, CancellationToken.None);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
