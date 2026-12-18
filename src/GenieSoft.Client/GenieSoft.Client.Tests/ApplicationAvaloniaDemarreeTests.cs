using Avalonia;
using Avalonia.Threading;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>L'application Avalonia partagée des tests est démarrée avant le premier test (RAPPORT.md §238).</summary>
public class ApplicationAvaloniaDemarreeTests
{
    /// <summary>Un <c>[Fact]</c> ordinaire, même lancé seul ou avant tout <c>[AvaloniaFact]</c>, trouve l'application déjà démarrée sur
    /// son propre thread UI : il ne peut plus devenir le thread UI d'Avalonia à sa place.</summary>
    [Fact]
    public void Un_test_ordinaire_trouve_l_application_Avalonia_deja_demarree()
    {
        Assert.NotNull(Application.Current);
        Assert.False(Dispatcher.UIThread.CheckAccess());
    }
}
