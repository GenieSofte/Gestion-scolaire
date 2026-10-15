using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre EnseignantsFicheViewModel.ModifierAsync — avant cette revue, la
/// fiche restait figée sur l'identité d'origine (NomAffiche, TelephoneAffiche,
/// QualificationAffichee, SpecialiteAffichee) même après un enregistrement
/// réussi dans la modale "Modifier", exactement la même famille de bug que
/// BasculerActifAsync (voir EnseignantsFicheViewModelBasculerActifTests).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsFicheViewModelModifierTests
{
    private sealed class FakeAffectationRepository : IAffectationEnseignantRepository
    {
        public Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AffectationEnseignantApiDto>>([]);
        public Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>([]);
        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeStatutEnseignantRepository(params StatutEnseignantApiDto[] statuts) : IStatutEnseignantRepository
    {
        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>(statuts);

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeDocumentEnseignantRepository : IDocumentEnseignantRepository
    {
        public Task<IReadOnlyList<DocumentEnseignantApiDto>> ObtenirDocumentsAsync(Guid enseignantId, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<DocumentEnseignantApiDto>>([]);
        public Task<Guid> DeposerDocumentAsync(Guid enseignantId, string type, string libelle, string nomFichier, byte[] contenuFichier, CancellationToken ct)
            => throw new NotSupportedException();
        public Task SupprimerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<(string NomFichier, string TypeContenu, byte[] Contenu)> TelechargerDocumentAsync(Guid enseignantId, Guid documentId, CancellationToken ct)
            => throw new NotSupportedException();
    }

    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>([]);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException();

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
            => Task.CompletedTask;

        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
            => throw new NotSupportedException();
    }

    /// <summary>Corrige le bug signalé en discutant du bouton Réactiver :
    /// même famille de défaut, étendue aux champs modifiables de l'identité
    /// (Nom/Téléphone/Qualification/Spécialité) — après un enregistrement
    /// réussi dans la modale "Modifier", la fiche doit refléter les
    /// nouvelles valeurs sans navigation ni rechargement manuel.</summary>
    [Fact]
    public async Task ModifierMetAJourLesChampsAffichesApresEnregistrementReussi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var statutId = Guid.NewGuid();
            var enseignant = new EnseignantLigne(
                Guid.NewGuid(), "Zeinabou", "Moussa", statutId, actif: true,
                telephone: "90000000", qualification: "Licence", specialite: "Mathématiques");
            ContexteFicheEnseignant.Prochain = enseignant;

            var vm = new EnseignantsFicheViewModel(
                new FakeAffectationRepository(), new FakeMatiereRepository(), new FakeClasseRepository(),
                new FakeStatutEnseignantRepository(new StatutEnseignantApiDto(statutId, "TITULAIRE", "Titulaire", true)),
                new FakeDocumentEnseignantRepository(), new FakeEnseignantRepository());

            Assert.Equal("Zeinabou Moussa", vm.NomAffiche);

            // ModifierCommand attend que la modale se ferme (ServiceModal.
            // OuvrirAsync) : ne pas l'attendre tout de suite, sous peine de
            // bloquer indéfiniment avant même que la modale n'ait pu s'ouvrir.
            var tache = vm.ModifierCommand.ExecuteAsync(null);
            var modale = Assert.IsType<ModifierEnseignantViewModel>(ServiceModal.Instance.ModalActif);
            modale.Prenom = "Fatouma";
            modale.Nom = "Alio";
            modale.Telephone = "91234567";
            modale.Qualification = "Master";
            modale.Specialite = "Physique";
            await modale.EnregistrerCommand.ExecuteAsync(null);
            await tache;

            Assert.Equal("Fatouma Alio", vm.NomAffiche);
            Assert.Equal("FA", vm.InitialesAffichees);
            Assert.Equal("91234567", vm.TelephoneAffiche);
            Assert.Equal("Master", vm.QualificationAffichee);
            Assert.Equal("Physique", vm.SpecialiteAffichee);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ModifierEnseignantViewModel modaleRestante)
                modaleRestante.AnnulerCommand.Execute(null);
            ContexteFicheEnseignant.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }
}
