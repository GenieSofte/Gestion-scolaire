using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.Views.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Diagnostic du signalement utilisateur « la fermeture de la barre de recherche ne
/// fonctionne pas » — teste RÉELLEMENT le clavier (Avalonia.Headless.KeyPressQwerty), pas seulement
/// le ViewModel : RecherchePaletteViewModelTests prouve déjà que AnnulerCommand ferme bien quand il
/// est exécuté directement, donc si ce signalement est vrai, le problème vit dans le câblage XAML
/// (le bouton invisible IsCancel) et seul un test qui fait réellement tourner le clavier Avalonia
/// peut le révéler.</summary>
public class RecherchePaletteViewEscapeTests
{
    private sealed class ReposVides : IEleveRepository, IEnseignantRepository, IClasseRepository
    {
        Task<IReadOnlyList<EleveApiDto>> IEleveRepository.ObtenirElevesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EleveApiDto>>([]);
        Task<Guid> IEleveRepository.CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        Task IEleveRepository.ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotImplementedException();
        Task IEleveRepository.ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotImplementedException();

        Task<IReadOnlyList<EnseignantApiDto>> IEnseignantRepository.ObtenirEnseignantsAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        Task<Guid> IEnseignantRepository.CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        Task IEnseignantRepository.ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        Task IEnseignantRepository.ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotImplementedException();

        Task<IReadOnlyList<ClasseApiDto>> IClasseRepository.ObtenirClassesAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        Task<Guid> IClasseRepository.CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        Task IClasseRepository.ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        Task IClasseRepository.ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotImplementedException();
        Task IClasseRepository.ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotImplementedException();
    }

    [AvaloniaFact]
    public async Task Echap_ferme_reellement_la_palette_via_le_clavier()
    {
        var depot = new ReposVides();
        var vm = new RecherchePaletteViewModel(depot, depot, depot);
        string? resultat = "jamais-ferme";
        var fermetureAppelee = false;
        vm.Rattacher(r => { fermetureAppelee = true; resultat = r; });

        var vue = new RecherchePaletteView { DataContext = vm };
        var fenetre = new Window { Width = 900, Height = 700, Content = vue };
        try
        {
            fenetre.Show();
            fenetre.Measure(new Avalonia.Size(900, 700));
            fenetre.Arrange(new Avalonia.Rect(0, 0, 900, 700));

            for (var i = 0; i < 50 && vm.EstEnChargement; i++) await Task.Delay(10);

            fenetre.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);

            Assert.True(fermetureAppelee, "Échap devrait appeler AnnulerCommand (bouton invisible IsCancel) et donc Fermer(null).");
            Assert.Null(resultat);
        }
        finally
        {
            fenetre.Close();
        }
    }
}
