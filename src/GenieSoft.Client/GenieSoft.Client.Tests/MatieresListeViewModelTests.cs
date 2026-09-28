using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la réécriture du 2026-09-20 (recommandation UX/UI validée) :
/// recherche/tri réellement câblés, et surtout le calcul de Cycles/
/// Coefficient/Enseignants depuis les vraies données (coefficients par
/// niveau + affectations), qui remplace les colonnes figées de la maquette
/// d'origine — voir le commentaire de tête de MatiereLigne.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class MatieresListeViewModelTests
{
    private static readonly Guid IdMaths = Guid.NewGuid();
    private static readonly Guid IdFrancais = Guid.NewGuid();
    private static readonly Guid IdNiveauSixieme = Guid.NewGuid();
    private static readonly Guid IdNiveauTerminale = Guid.NewGuid();
    private static readonly Guid IdAnnee = Guid.NewGuid();
    private static readonly Guid IdEnseignant1 = Guid.NewGuid();
    private static readonly Guid IdEnseignant2 = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>(
            [
                new MatiereApiDto(IdMaths, "Mathématiques", "MATH"),
                new MatiereApiDto(IdFrancais, "Français", "FR"),
            ]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;

        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => Task.CompletedTask;
    }

    private sealed class FakeCoefficientMatiereRepository : ICoefficientMatiereRepository
    {
        public Task<IReadOnlyList<CoefficientMatiereApiDto>> ObtenirCoefficientsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CoefficientMatiereApiDto>>(
            [
                // Mathématiques : coefficient différent en 6ème et en Terminale —
                // c'est exactement ce que la maquette d'origine ne pouvait pas
                // représenter (un seul champ Coefficient par matière).
                new CoefficientMatiereApiDto(Guid.NewGuid(), IdMaths, IdNiveauSixieme, IdAnnee, 3m),
                new CoefficientMatiereApiDto(Guid.NewGuid(), IdMaths, IdNiveauTerminale, IdAnnee, 5m),
                // Français : aucun coefficient configuré -> "Non configuré"/"—".
            ]);

        public Task<Guid> CreerCoefficientAsync(CreerCoefficientMatiereApiRequest requete, CancellationToken ct)
            => Task.FromResult(Guid.NewGuid());
    }

    private sealed class FakeNiveauClasseRepository : INiveauClasseRepository
    {
        public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>(
            [
                new NiveauClasseApiDto(IdNiveauSixieme, "6ème", CycleApi.College),
                new NiveauClasseApiDto(IdNiveauTerminale, "Terminale", CycleApi.Lycee),
            ]);
        public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>(
            [
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant1, IdClasse, IdMaths, IdAnnee, null, null, ProfesseurPrincipal: true),
                new AffectationEnseignantApiDto(Guid.NewGuid(), IdEnseignant2, IdClasse, IdMaths, IdAnnee, null, null, ProfesseurPrincipal: false),
            ]);

        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static MatieresListeViewModel CreerViewModelConnecte()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new MatieresListeViewModel(
            new FakeMatiereRepository(), new FakeCoefficientMatiereRepository(),
            new FakeNiveauClasseRepository(), new FakeAffectationRepository());
    }

    [Fact]
    public void CalculeLesCyclesEtLeCoefficientReelsDepuisLesCoefficientsParNiveau()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            var maths = vm.LignesAffichees[0].Nom == "Mathématiques" ? vm.LignesAffichees[0] : vm.LignesAffichees[1];
            var francais = maths == vm.LignesAffichees[0] ? vm.LignesAffichees[1] : vm.LignesAffichees[0];

            Assert.Equal("Collège, Lycée", maths.CyclesAffiche);
            Assert.Equal("3 – 5", maths.CoefficientAffiche);
            Assert.Equal(2, maths.NombreEnseignants);
            Assert.Equal(1, maths.NombreClasses);

            Assert.Equal("Non configuré", francais.CyclesAffiche);
            Assert.False(francais.CyclesConfigures);
            Assert.Equal("—", francais.CoefficientAffiche);
            Assert.Equal(0, francais.NombreEnseignants);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void LaRechercheFiltreLesLignesParNomOuCode()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Equal(2, vm.LignesAffichees.Count);

            vm.TermeRecherche = "FR";
            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Français", vm.LignesAffichees[0].Nom);

            vm.TermeRecherche = "";
            Assert.Equal(2, vm.LignesAffichees.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void BasculerTriInverseLOrdreAlphabetique()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.True(vm.TriAscendant);
            Assert.Equal("Français", vm.LignesAffichees[0].Nom);

            vm.BasculerTriCommand.Execute(null);

            Assert.False(vm.TriAscendant);
            Assert.Equal("Mathématiques", vm.LignesAffichees[0].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void SelectionnerUneLigneOuvreLaModaleDApercu()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = CreerViewModelConnecte();
            Assert.Null(ServiceModal.Instance.ModalActif);

            vm.LigneConsultee = vm.LignesAffichees[0];

            Assert.IsType<GenieSoft.Client.ViewModels.Modals.MatiereApercuViewModel>(ServiceModal.Instance.ModalActif);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is GenieSoft.Client.ViewModels.Modals.MatiereApercuViewModel modal)
            {
                modal.AnnulerCommand.Execute(null);
            }
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public void VoirFicheTransmetLaLigneReelleAContexteFicheMatiereEtDemandeLaNavigation()
    {
        SessionUtilisateur.Fermer();
        ContexteFicheMatiere.Prochain = null;
        try
        {
            var vm = CreerViewModelConnecte();
            var ligne = vm.LignesAffichees[0];
            string? ecranDemande = null;
            vm.NavigationDemandee += (_, ecran) => ecranDemande = ecran;

            vm.VoirFicheCommand.Execute(ligne);

            Assert.Same(ligne, ContexteFicheMatiere.Prochain);
            Assert.Equal("matieres-fiche", ecranDemande);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ContexteFicheMatiere.Prochain = null;
        }
    }
}
