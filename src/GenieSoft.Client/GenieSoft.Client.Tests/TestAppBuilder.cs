using Avalonia;
using Avalonia.Headless;
using GenieSoft.Client;

[assembly: AvaloniaTestApplication(typeof(GenieSoft.Client.Tests.TestAppBuilder))]
[assembly: Avalonia.Headless.AvaloniaTestIsolation(Avalonia.Headless.AvaloniaTestIsolationLevel.PerAssembly)]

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
