using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre le bloc "Classe" optionnel ajouté à ElevesNouveauViewModel le
/// 2026-10-02 (recommandation d'équipe — voir le commentaire de tête du
/// ViewModel) : rempli, il doit déclencher POST /api/inscriptions juste après
/// la création de l'élève, sans jamais empêcher cette dernière si
/// l'inscription elle-même échoue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesNouveauViewModelTests
{
    private static readonly Guid IdEtablissement = Guid.NewGuid();
    private static readonly Guid IdStatut = Guid.NewGuid();
    private static readonly Guid IdClasse = Guid.NewGuid();
    private static readonly Guid IdAnneeDeLaClasse = Guid.NewGuid();
    private static readonly Guid IdEleveCree = Guid.NewGuid();

    private sealed class FakeEleveRepository(params EleveApiDto[] elevesExistants) : IEleveRepository
    {
        public List<CreerEleveApiRequest> Creations { get; } = [];

        /// <summary>Non null, CreerEleveAsync lève cette exception au lieu de
        /// réussir — permet de tester le message d'échec personnalisé sans
        /// dupliquer le faux (RAPPORT.md §39.15).</summary>
        public Exception? EchecCreation { get; set; }

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveApiDto>>(elevesExistants);

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
        {
            if (EchecCreation is not null) throw EchecCreation;
            Creations.Add(requete);
            return Task.FromResult(IdEleveCree);
        }

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true)]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeTuteurRepository : ITuteurRepository
    {
        public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TuteurApiDto>>([]);
        public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test (bloc Tuteur laissé vide).");
    }

    private sealed class FakeEleveTuteurRepository : IEleveTuteurRepository
    {
        public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EleveTuteurApiDto>>([]);
        public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test (bloc Tuteur laissé vide).");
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

    /// <summary>Lève l'exception fournie à chaque appel (ou aucune si null) — permet de
    /// tester aussi bien le succès que l'échec de l'inscription sans dupliquer le faux.</summary>
    private sealed class FakeInscriptionRepository(Exception? echecCreation = null) : IInscriptionRepository
    {
        public List<CreerInscriptionApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            if (echecCreation is not null) throw echecCreation;
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeServicePhotoEleve : IServicePhotoEleve
    {
        public Task<string> EnregistrerAsync(Stream contenu, string nomFichierOriginal, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
        public string? ResoudreChemin(string? nomFichier) => null;
    }

    private static async Task<(ElevesNouveauViewModel Vm, FakeEleveRepository Eleves, FakeInscriptionRepository Inscriptions)> CreerViewModelPretAsync(
        Exception? echecInscription = null, params EleveApiDto[] elevesExistants)
    {
        SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
        var eleves = new FakeEleveRepository(elevesExistants);
        var inscriptions = new FakeInscriptionRepository(echecInscription);
        var vm = new ElevesNouveauViewModel(
            eleves, new FakeStatutEleveRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
            new FakeClasseRepository(), inscriptions, new FakeServicePhotoEleve());

        for (var i = 0; i < 100 && vm.EstChargementStatuts; i++) await Task.Delay(10);

        vm.Matricule = "NE-0001";
        vm.Prenom = "Aïcha";
        vm.Nom = "Boubacar";
        vm.DateNaissance = new DateTimeOffset(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);
        vm.StatutSelectionne = new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true);

        return (vm, eleves, inscriptions);
    }

    [Fact]
    public async Task Classe_non_selectionnee_ne_cree_aucune_inscription()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync();

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Empty(inscriptions.Creations);
            Assert.Equal("Inscription de Aïcha Boubacar enregistrée avec succès.", vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §106 : l'adresse est facultative, nettoyée à l'envoi, bornée à 250 caractères et remise à zéro après une inscription.</summary>
    [Fact]
    public async Task Adresse_est_envoyee_nettoyee_puis_le_champ_est_remis_a_zero()
    {
        try
        {
            var (vm, eleves, _) = await CreerViewModelPretAsync();
            vm.Adresse = "  Quartier Boukoki, Niamey  ";

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Equal("Quartier Boukoki, Niamey", Assert.Single(eleves.Creations).Adresse);
            Assert.Equal(string.Empty, vm.Adresse);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Adresse_vide_n_envoie_rien_et_adresse_trop_longue_bloque_l_inscription()
    {
        try
        {
            var (vm, eleves, _) = await CreerViewModelPretAsync();

            await vm.InscrireCommand.ExecuteAsync(null);
            Assert.Null(Assert.Single(eleves.Creations).Adresse);

            vm.Matricule = "NE-0002";
            vm.Prenom = "Aïcha";
            vm.Nom = "Boubacar";
            vm.DateNaissance = new DateTimeOffset(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);
            vm.StatutSelectionne = new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true);
            vm.Adresse = new string('A', 251);
            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Equal("L'adresse ne doit pas dépasser 250 caractères.", vm.AdresseErreur);
            Assert.Single(eleves.Creations);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Classe_selectionnee_cree_une_inscription_Nouvelle_apres_leleve_puis_se_reinitialise()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync();
            vm.ClasseSelectionnee = new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null);

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Single(inscriptions.Creations);
            var requete = inscriptions.Creations[0];
            Assert.Equal(IdEleveCree, requete.EleveId);
            Assert.Equal(IdClasse, requete.ClasseId);
            Assert.Equal(IdAnneeDeLaClasse, requete.AnneeScolaireId);
            Assert.Equal(TypeInscriptionApi.Nouvelle, requete.TypeInscription);
            Assert.Equal("Inscription de Aïcha Boubacar enregistrée avec succès.", vm.StatutFormulaire);
            Assert.Null(vm.ClasseSelectionnee);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Echec_de_linscription_naffecte_pas_la_creation_de_leleve_et_avertit()
    {
        try
        {
            var (vm, eleves, inscriptions) = await CreerViewModelPretAsync(
                echecInscription: new AppelApiEchoueException("La classe est déjà pleine."));
            vm.ClasseSelectionnee = new ClasseApiDto(IdClasse, "3ème A", Guid.NewGuid(), null, IdAnneeDeLaClasse, 40, CycleApi.College, TypeEnseignementApi.General, null);

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Single(eleves.Creations);
            Assert.Single(inscriptions.Creations);
            Assert.Contains("Inscription de Aïcha Boubacar enregistrée avec succès.", vm.StatutFormulaire);
            Assert.Contains("L'affectation à la classe n'a pas pu être enregistrée", vm.StatutFormulaire);
            Assert.Contains("La classe est déjà pleine.", vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.13 : validation vivante — chaque champ se
    /// revalide à son propre changement, pas seulement au clic sur
    /// "Inscrire l'élève".</summary>
    [Fact]
    public async Task Matricule_trop_long_est_signale_en_direct_puis_se_dissipe_une_fois_corrige()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync();

            vm.Matricule = new string('A', 51);
            Assert.Equal("Le matricule ne doit pas dépasser 50 caractères.", vm.MatriculeErreur);

            vm.Matricule = new string('A', 50);
            Assert.Null(vm.MatriculeErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Date_de_naissance_dans_le_futur_est_signalee_en_direct()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync();

            vm.DateNaissance = DateTimeOffset.Now.Date.AddDays(1);

            Assert.Equal("La date de naissance ne peut pas être dans le futur.", vm.DateNaissanceErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Date_de_naissance_vieille_de_plus_de_100_ans_est_signalee_en_direct()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync();

            vm.DateNaissance = DateTimeOffset.Now.Date.AddYears(-101);

            Assert.Equal("Cette date de naissance semble incorrecte.", vm.DateNaissanceErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Prenom_trop_long_est_signale_en_direct()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync();

            vm.Prenom = new string('A', 101);

            Assert.Equal("Le prénom ne doit pas dépasser 100 caractères.", vm.PrenomErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Matricule_deja_utilise_declenche_un_avertissement_non_bloquant()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync(
                elevesExistants: [new EleveApiDto(Guid.NewGuid(), "NE-EXISTANT", "Autre", "Élève", Guid.NewGuid(), true)]);

            vm.Matricule = "NE-EXISTANT";
            Assert.NotNull(vm.MatriculeAvertissement);
            Assert.Null(vm.MatriculeErreur); // avertissement non bloquant, pas une erreur

            vm.Matricule = "NE-TOUT-A-FAIT-NOUVEAU";
            Assert.Null(vm.MatriculeAvertissement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>Avant RAPPORT.md §39.13, cocher cette case seule (sans
    /// remplir Prénom/Nom/Téléphone du tuteur) était silencieusement
    /// ignoré à l'envoi — BlocTuteurEstRempli ne regardait pas les cases.</summary>
    [Fact]
    public async Task Cocher_Responsable_du_paiement_seul_rend_Prenom_Nom_Telephone_du_tuteur_obligatoires()
    {
        try
        {
            var (vm, _, _) = await CreerViewModelPretAsync();

            vm.TuteurEstPayeur = true;

            Assert.NotNull(vm.TuteurPrenomErreur);
            Assert.NotNull(vm.TuteurNomErreur);
            Assert.NotNull(vm.TuteurTelErreur);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ChampsObligatoiresRestants_decroit_a_mesure_que_le_formulaire_se_remplit()
    {
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", IdEtablissement, "Test", []);
            var vm = new ElevesNouveauViewModel(
                new FakeEleveRepository(), new FakeStatutEleveRepository(), new FakeTuteurRepository(), new FakeEleveTuteurRepository(),
                new FakeClasseRepository(), new FakeInscriptionRepository(), new FakeServicePhotoEleve());
            for (var i = 0; i < 100 && vm.EstChargementStatuts; i++) await Task.Delay(10);

            Assert.Equal("5 champs obligatoires restants.", vm.ChampsObligatoiresRestants);

            vm.Matricule = "NE-0001";
            vm.Prenom = "Aïcha";
            vm.Nom = "Boubacar";
            vm.DateNaissance = new DateTimeOffset(2010, 1, 1, 0, 0, 0, TimeSpan.Zero);
            vm.StatutSelectionne = new StatutEleveApiDto(IdStatut, "ACTIF", "Actif", true);

            Assert.Equal("Tous les champs obligatoires sont remplis.", vm.ChampsObligatoiresRestants);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    /// <summary>RAPPORT.md §39.15 : un échec AVANT même la création de
    /// l'élève (matricule déjà pris, etc.) nomme désormais l'élève dans le
    /// message au lieu de se limiter au texte brut de l'exception.</summary>
    [Fact]
    public async Task Echec_de_la_creation_nomme_leleve_dans_le_message()
    {
        try
        {
            var (vm, eleves, _) = await CreerViewModelPretAsync();
            eleves.EchecCreation = new AppelApiEchoueException("Ce numéro matricule est déjà utilisé.");

            await vm.InscrireCommand.ExecuteAsync(null);

            Assert.Empty(eleves.Creations);
            Assert.Equal("Impossible d'inscrire Aïcha Boubacar : Ce numéro matricule est déjà utilisé.", vm.StatutFormulaire);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
