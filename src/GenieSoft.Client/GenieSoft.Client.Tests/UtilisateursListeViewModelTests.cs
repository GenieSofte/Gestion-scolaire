using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Utilisateurs;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le recâblage du 2026-09-22 ("Voir la fiche" navigue réellement) et
/// la réécriture du 2026-10-06 (RAPPORT.md §62) : recherche/filtre de
/// statut/tri désormais réellement appliqués, export CSV câblé.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class UtilisateursListeViewModelTests
{
    private static readonly Guid IdActif1 = Guid.NewGuid();
    private static readonly Guid IdActif2 = Guid.NewGuid();
    private static readonly Guid IdInactif = Guid.NewGuid();

    private sealed class FakeUtilisateurRepository(IReadOnlyList<UtilisateurApiDto>? utilisateurs = null) : IUtilisateurRepository
    {
        public Task<IReadOnlyList<UtilisateurApiDto>> ObtenirUtilisateursAsync(CancellationToken ct)
            => Task.FromResult(utilisateurs ?? [new UtilisateurApiDto(Guid.NewGuid(), "amadou.souley", "Amadou Souley", true, null, null, null, 0, null)]);

        public Task<CreerUtilisateurResultat> CreerUtilisateurAsync(CreerUtilisateurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerMonMotDePasseAsync(ChangerMotDePasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task<string> ReinitialiserMotDePasseAsync(Guid utilisateurId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ChangerStatutActifAsync(Guid utilisateurId, bool actif, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static async Task<UtilisateursListeViewModel> CreerViewModelConnecteAsync(IReadOnlyList<UtilisateurApiDto>? utilisateurs = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        var vm = new UtilisateursListeViewModel(new FakeUtilisateurRepository(utilisateurs));
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return vm;
    }

    private static List<UtilisateurApiDto> JeuDeDonneesMixte() =>
    [
        new(IdActif1, "a.diallo", "Awa Diallo", true, "+227 90000001", "a.diallo@ecole.ne", null, 0, null),
        new(IdActif2, "b.moussa", "Boubacar Moussa", true, null, null, null, 0, null),
        new(IdInactif, "c.sankara", "Clarisse Sankara", false, null, null, null, 0, null),
    ];

    [Fact]
    public async Task VoirFicheTransmetLaLigneReelleAContexteFicheUtilisateurEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheUtilisateur.Prochain = null;
        try
        {
            var vm = await CreerViewModelConnecteAsync();
            var ligne = Assert.Single(vm.Lignes);
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirFicheCommand.Execute(ligne);

            Assert.Same(ligne, ContexteFicheUtilisateur.Prochain);
            Assert.Equal("utilisateurs-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheUtilisateur.Prochain = null;
        }
    }

    [Fact]
    public async Task FiltreStatutParDefautNAfficheQueLesComptesActifs()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            Assert.Equal(3, vm.Lignes.Count);
            Assert.Equal(2, vm.LignesAffichees.Count);
            Assert.DoesNotContain(vm.LignesAffichees, l => l.Id == IdInactif);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task RetirerFiltreStatutAfficheAussiLesComptesInactifs()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            vm.RetirerFiltreStatutCommand.Execute(null);

            Assert.Equal(3, vm.LignesAffichees.Count);
            Assert.Contains(vm.LignesAffichees, l => l.Id == IdInactif);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task RechercheFiltreParNomOuIdentifiant()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());

            vm.TermeRecherche = "moussa";

            Assert.Equal(1, vm.LignesAffichees.Count);
            Assert.Equal(IdActif2, vm.LignesAffichees[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task BasculerTriInverseLOrdreAlphabetique()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());
            var premierCroissant = vm.LignesAffichees[0].Nom;

            vm.BasculerTriCommand.Execute(null);

            Assert.NotEqual(premierCroissant, vm.LignesAffichees[0].Nom);
            Assert.Equal(vm.LignesAffichees.OrderByDescending(l => l.Nom, StringComparer.OrdinalIgnoreCase).Select(l => l.Nom), vm.LignesAffichees.Select(l => l.Nom));
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ConstruireExportCsvNExporteQueLaSelection()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = await CreerViewModelConnecteAsync(JeuDeDonneesMixte());
            vm.RetirerFiltreStatutCommand.Execute(null);
            vm.Lignes.Single(l => l.Id == IdActif1).EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = System.Text.Encoding.UTF8.GetString(contenu);

            Assert.EndsWith(".csv", nomFichier);
            Assert.Contains("Awa Diallo", texte);
            Assert.DoesNotContain("Boubacar Moussa", texte);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [AvaloniaFact]
    public void ConstructeurParameterless_resout_via_le_conteneur_sans_exception()
    {
        var vm = new UtilisateursListeViewModel();

        Assert.NotNull(vm);
    }
}
