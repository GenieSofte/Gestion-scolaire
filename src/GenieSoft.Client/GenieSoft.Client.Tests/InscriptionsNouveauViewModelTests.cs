using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Inscriptions;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le champ Élève filtrant (2026-10-02, recommandation d'équipe) et
/// l'audit/revue du même jour (RAPPORT.md §39.14) : navigation réellement
/// câblée (Annuler/fil d'Ariane ne faisaient rien avant), année scolaire
/// reprise de la classe choisie (plus de champ séparé pouvant diverger),
/// avertissement non bloquant de double inscription.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class InscriptionsNouveauViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdAicha = Guid.NewGuid();
    private static readonly Guid IdMoussa = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnneeDeLaClasse = Guid.NewGuid();

    private sealed class FakeInscriptionRepository(params InscriptionApiDto[] inscriptionsExistantes) : IInscriptionRepository
    {
        public List<CreerInscriptionApiRequest> Creations { get; } = [];

        /// <summary>Non null, CreerInscriptionAsync lève cette exception au
        /// lieu de réussir — permet de tester le message d'échec personnalisé
        /// sans dupliquer le faux (RAPPORT.md §39.15).</summary>
        public Exception? EchecCreation { get; set; }

        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>(inscriptionsExistantes);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>([
                new EleveApiDto(IdAicha, "NE-0001", "Aïcha", "Boubacar", Guid.NewGuid(), true),
                new EleveApiDto(IdMoussa, "NE-0002", "Moussa", "Adamou", Guid.NewGuid(), true),
            ]);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ClasseApiDto>>([
                new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null),
            ]);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static async Task<(InscriptionsNouveauViewModel Vm, FakeInscriptionRepository Inscriptions)> CreerViewModelPretAsync(
        params InscriptionApiDto[] inscriptionsExistantes)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var inscriptions = new FakeInscriptionRepository(inscriptionsExistantes);
        var vm = new InscriptionsNouveauViewModel(inscriptions, new FakeEleveRepository(), new FakeClasseRepository());

        for (var i = 0; i < 100 && vm.EstChargementReferences; i++) await Task.Delay(10);
        return (vm, inscriptions);
    }

    private static ClasseApiDto LaClasse() =>
        new(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null);

    [Fact]
    public async Task Terme_vide_montre_tous_les_eleves()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            Assert.Equal(2, vm.ElevesFiltres.Count);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_par_prenom_insensible_a_la_casse()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "aïCHA";

            Assert.Single(vm.ElevesFiltres);
            Assert.Equal(IdAicha, vm.ElevesFiltres[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Filtre_par_matricule()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "0002";

            Assert.Single(vm.ElevesFiltres);
            Assert.Equal(IdMoussa, vm.ElevesFiltres[0].Id);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Terme_sans_correspondance_vide_la_liste()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();

            vm.TermeRechercheEleve = "Zoulkifi";

            Assert.Empty(vm.ElevesFiltres);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.14 : "Annuler" n'avait aucun Command avant
    /// cette revue — clic sans aucun effet.</summary>
    [Fact]
    public async Task AnnulerCommand_demande_la_navigation_vers_la_liste_des_eleves()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();
            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.AnnulerCommand.Execute(null);

            Assert.Equal("eleves", cleDemandee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task RetournerVersListe_demande_la_navigation_vers_la_liste_des_eleves()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();
            string? cleDemandee = null;
            vm.NavigationDemandee += (_, cle) => cleDemandee = cle;

            vm.RetournerVersListe();

            Assert.Equal("eleves", cleDemandee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.14 : le champ "Année scolaire" séparé a été
    /// retiré — l'année part désormais TOUJOURS de la classe choisie.</summary>
    [Fact]
    public async Task Creer_reprend_lannee_scolaire_de_la_classe_choisie()
    {
        try
        {
            var (vm, inscriptions) = await CreerViewModelPretAsync();
            vm.EleveSelectionne = (await new FakeEleveRepository().ObtenirElevesAsync(TestContext.Current.CancellationToken))[0];
            vm.ClasseSelectionnee = LaClasse();

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Single(inscriptions.Creations);
            Assert.Equal(IdAnneeDeLaClasse, inscriptions.Creations[0].AnneeScolaireId);
            Assert.Equal(IdClasse, inscriptions.Creations[0].ClasseId);
            Assert.Equal("Inscription de Aïcha Boubacar dans 3ème A (Nouvelle) enregistrée avec succès.", vm.StatutFormulaire);
            Assert.Null(vm.EleveSelectionne);
            Assert.Null(vm.ClasseSelectionnee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.14 : avertissement non bloquant si l'élève a
    /// déjà une inscription pour l'année de la classe choisie — détecté côté
    /// client depuis GET /api/inscriptions, le serveur reste seul juge
    /// final.</summary>
    [Fact]
    public async Task Avertissement_apparait_si_leleve_a_deja_une_inscription_pour_lannee_de_la_classe()
    {
        try
        {
            var eleve = (await new FakeEleveRepository().ObtenirElevesAsync(TestContext.Current.CancellationToken))[0];
            var (vm, _) = await CreerViewModelPretAsync(
                new InscriptionApiDto(Guid.NewGuid(), eleve.Id, IdAnneeDeLaClasse, Guid.NewGuid(), TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive));

            vm.EleveSelectionne = eleve;
            Assert.Null(vm.InscriptionAvertissement);

            vm.ClasseSelectionnee = LaClasse();
            Assert.NotNull(vm.InscriptionAvertissement);
            Assert.Null(vm.EleveErreur); // avertissement non bloquant, pas une erreur

            vm.ClasseSelectionnee = null;
            Assert.Null(vm.InscriptionAvertissement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.14 : validation vivante — EleveErreur se
    /// recalcule à chaque changement, pas seulement au clic sur "Inscrire
    /// l'élève".</summary>
    [Fact]
    public async Task EleveErreur_se_dissipe_en_direct_une_fois_un_eleve_choisi()
    {
        try
        {
            var (vm, _) = await CreerViewModelPretAsync();
            var eleve = (await new FakeEleveRepository().ObtenirElevesAsync(TestContext.Current.CancellationToken))[0];

            await vm.CreerCommand.ExecuteAsync(null);
            Assert.NotNull(vm.EleveErreur);

            vm.EleveSelectionne = eleve;
            Assert.Null(vm.EleveErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.15 : un échec nomme désormais l'élève et la
    /// classe dans le message, au lieu de se limiter au texte brut de
    /// l'exception serveur.</summary>
    [Fact]
    public async Task Echec_de_la_creation_nomme_leleve_et_la_classe_dans_le_message()
    {
        try
        {
            var (vm, inscriptions) = await CreerViewModelPretAsync();
            inscriptions.EchecCreation = new DomainException("Cet élève a déjà une inscription pour cette année scolaire.");
            vm.EleveSelectionne = (await new FakeEleveRepository().ObtenirElevesAsync(TestContext.Current.CancellationToken))[0];
            vm.ClasseSelectionnee = LaClasse();

            await vm.CreerCommand.ExecuteAsync(null);

            Assert.Empty(inscriptions.Creations);
            Assert.Equal(
                "Impossible d'inscrire Aïcha Boubacar dans 3ème A : Cet élève a déjà une inscription pour cette année scolaire.",
                vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
