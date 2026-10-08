using GenieSoft.Client.Services;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>
/// Couvre ServiceTheme (RAPPORT.md, badge du pied de sidebar) — extrait de
/// ParametresApparenceViewModel pour être partagé avec la bascule rapide du
/// badge. Collection séquentielle : ThemeSelectionne est un état statique
/// partagé par tout le processus de test (comme SessionUtilisateur),
/// y compris avec ParametresApparenceViewModelTests/AppShell*Tests.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceThemeTests
{
    [Fact]
    public void Definir_met_a_jour_ThemeSelectionne_et_leve_Changed()
    {
        var leve = false;
        ServiceTheme.Changed += Handler;
        try
        {
            ServiceTheme.Definir("dark");

            Assert.Equal("dark", ServiceTheme.ThemeSelectionne);
            Assert.True(leve);
        }
        finally
        {
            ServiceTheme.Changed -= Handler;
            ServiceTheme.Definir("system");
        }

        void Handler(object? sender, System.EventArgs e) => leve = true;
    }

    [Fact]
    public void EstSombreActuellement_reflete_une_valeur_explicite()
    {
        ServiceTheme.Definir("dark");
        try
        {
            Assert.True(ServiceTheme.EstSombreActuellement());
        }
        finally
        {
            ServiceTheme.Definir("system");
        }

        ServiceTheme.Definir("light");
        Assert.False(ServiceTheme.EstSombreActuellement());
        ServiceTheme.Definir("system");
    }

    [Fact]
    public void Basculer_alterne_entre_clair_et_sombre()
    {
        ServiceTheme.Definir("light");
        try
        {
            ServiceTheme.Basculer();
            Assert.Equal("dark", ServiceTheme.ThemeSelectionne);

            ServiceTheme.Basculer();
            Assert.Equal("light", ServiceTheme.ThemeSelectionne);
        }
        finally
        {
            ServiceTheme.Definir("system");
        }
    }

    [Fact]
    public void Basculer_depuis_systeme_force_toujours_une_valeur_explicite()
    {
        ServiceTheme.Definir("system");

        ServiceTheme.Basculer();

        try
        {
            Assert.NotEqual("system", ServiceTheme.ThemeSelectionne);
        }
        finally
        {
            ServiceTheme.Definir("system");
        }
    }
}
