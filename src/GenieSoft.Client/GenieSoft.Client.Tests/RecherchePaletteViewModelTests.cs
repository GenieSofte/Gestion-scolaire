using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

[Collection("État applicatif statique séquentiel")]
public class RecherchePaletteViewModelTests
{
    private sealed class FauxEleves(IReadOnlyList<EleveApiDto> eleves, bool leveUneErreur = false) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) =>
            leveUneErreur ? throw new InvalidOperationException("Panne simulée") : Task.FromResult(eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FauxEnseignants(IReadOnlyList<EnseignantApiDto> enseignants) : IEnseignantRepository
    {
        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => Task.FromResult(enseignants);
        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FaussesClasses(IReadOnlyList<ClasseApiDto> classes) : IClasseRepository
    {
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult(classes);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotImplementedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private static readonly EleveApiDto Eleve1 = new(Guid.NewGuid(), "MAT-001", "Awa", "Diallo", Guid.NewGuid(), true);
    private static readonly EleveApiDto Eleve2 = new(Guid.NewGuid(), "MAT-002", "Moussa", "Traoré", Guid.NewGuid(), true);
    private static readonly EnseignantApiDto Enseignant1 =
        new(Guid.NewGuid(), "Fatou", "Koné", Guid.NewGuid(), true, "ENS-010", null, null, null, null);
    private static readonly ClasseApiDto Classe1 =
        new(Guid.NewGuid(), "CM2 A", Guid.NewGuid(), null, Guid.NewGuid(), 30, CycleApi.Primaire, TypeEnseignementApi.General, "Salle 3");

    private static async Task<RecherchePaletteViewModel> CreerEtChargerAsync(
        IReadOnlyList<EleveApiDto>? eleves = null, IReadOnlyList<EnseignantApiDto>? enseignants = null,
        IReadOnlyList<ClasseApiDto>? classes = null, bool leveUneErreur = false)
    {
        var vm = new RecherchePaletteViewModel(
            new FauxEleves(eleves ?? [], leveUneErreur),
            new FauxEnseignants(enseignants ?? []),
            new FaussesClasses(classes ?? []));

        // Laisse le chargement fire-and-forget du constructeur se terminer avant que le test
        // n'inspecte l'état — même contrainte que tout ViewModel de ce projet qui charge en
        // arrière-plan dès sa construction (ex. TableauDeBordViewModelTests).
        for (var i = 0; i < 50 && vm.EstEnChargement; i++) await Task.Delay(10);

        return vm;
    }

    /// <summary>Bug du 2026-12-22 (Travail 24c) : après « Préparer 2027-2028 », chercher « 3ème » montrait deux « 3ème A » identiques.</summary>
    [Fact]
    public async Task Recherche_ne_montre_que_les_classes_de_l_annee_affichee()
    {
        var enCours = new AnneeScolaireApiDto(Guid.NewGuid(), "2026-2027", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(7));
        var preparee = new AnneeScolaireApiDto(Guid.NewGuid(), "2027-2028", DateTime.Today.AddMonths(10), DateTime.Today.AddMonths(19), "EnPreparation");
        AnneeActive.Definir([enCours, preparee], DateTime.Today);
        try
        {
            var classe = Classe1 with { Id = Guid.NewGuid(), Nom = "3ème A", AnneeScolaireId = enCours.Id };
            var vm = await CreerEtChargerAsync(classes: [classe, classe with { Id = Guid.NewGuid(), AnneeScolaireId = preparee.Id }]);

            vm.TermeRecherche = "3ème";

            Assert.Single(vm.ResultatsClasses);
        }
        finally
        {
            AnneeActive.Reinitialiser();
        }
    }

    [Fact]
    public async Task Recherche_sur_le_prenom_ou_le_nom_trouve_leleve()
    {
        var vm = await CreerEtChargerAsync(eleves: [Eleve1, Eleve2]);

        vm.TermeRecherche = "diallo";

        var resultat = Assert.Single(vm.ResultatsEleves);
        Assert.Equal("Awa Diallo", resultat.Titre);
        Assert.Equal("Élève · MAT-001", resultat.SousTitre);
    }

    [Fact]
    public async Task Recherche_sur_le_matricule_trouve_leleve()
    {
        var vm = await CreerEtChargerAsync(eleves: [Eleve1, Eleve2]);

        vm.TermeRecherche = "mat-002";

        Assert.Single(vm.ResultatsEleves, r => r.Titre == "Moussa Traoré");
    }

    [Fact]
    public async Task Recherche_sur_le_code_enseignant_trouve_lenseignant()
    {
        var vm = await CreerEtChargerAsync(enseignants: [Enseignant1]);

        vm.TermeRecherche = "ens-010";

        Assert.Single(vm.ResultatsEnseignants, r => r.Titre == "Fatou Koné");
    }

    [Fact]
    public async Task Recherche_sur_le_nom_de_classe_trouve_la_classe()
    {
        var vm = await CreerEtChargerAsync(classes: [Classe1]);

        vm.TermeRecherche = "cm2";

        Assert.Single(vm.ResultatsClasses, r => r.Titre == "CM2 A");
    }

    [Fact]
    public async Task Recherche_sur_un_libelle_decran_trouve_lecran()
    {
        var vm = await CreerEtChargerAsync();

        vm.TermeRecherche = "finan";

        Assert.Single(vm.ResultatsEcrans, r => r.Titre == "Finances");
    }

    [Fact]
    public async Task Aucune_correspondance_nulle_part_signale_AucunResultat()
    {
        var vm = await CreerEtChargerAsync(eleves: [Eleve1]);

        vm.TermeRecherche = "zzzzz-introuvable";

        Assert.True(vm.AucunResultat);
        Assert.Empty(vm.ResultatsEleves);
    }

    [Fact]
    public async Task Terme_vide_naffiche_aucun_resultat_ni_letat_AucunResultat()
    {
        var vm = await CreerEtChargerAsync(eleves: [Eleve1]);

        vm.TermeRecherche = "   ";

        Assert.False(vm.AucunResultat);
        Assert.Empty(vm.ResultatsEleves);
    }

    [Fact]
    public async Task Une_erreur_de_chargement_affiche_un_message_humain_plutot_que_rien()
    {
        var vm = await CreerEtChargerAsync(leveUneErreur: true);

        Assert.False(vm.EstEnChargement);
        Assert.NotNull(vm.ErreurChargement);
        Assert.DoesNotContain("InvalidOperationException", vm.ErreurChargement);
    }

    [Fact]
    public async Task Selectionner_un_eleve_pose_ContexteFicheEleve_et_ferme_avec_la_cle_fiche()
    {
        var vm = await CreerEtChargerAsync(eleves: [Eleve1]);
        vm.TermeRecherche = "awa";
        string? cleFermeture = null;
        vm.Rattacher(cle => cleFermeture = cle);

        vm.SelectionnerCommand.Execute(Assert.Single(vm.ResultatsEleves));

        Assert.Equal("eleves-fiche", cleFermeture);
        Assert.NotNull(ContexteFicheEleve.Prochain);
        Assert.Equal("Awa", ContexteFicheEleve.Prochain!.Prenom);
        ContexteFicheEleve.Prochain = null;
    }

    [Fact]
    public async Task Selectionner_un_enseignant_pose_ContexteFicheEnseignant_et_ferme_avec_la_cle_fiche()
    {
        var vm = await CreerEtChargerAsync(enseignants: [Enseignant1]);
        vm.TermeRecherche = "koné";
        string? cleFermeture = null;
        vm.Rattacher(cle => cleFermeture = cle);

        vm.SelectionnerCommand.Execute(Assert.Single(vm.ResultatsEnseignants));

        Assert.Equal("enseignants-fiche", cleFermeture);
        Assert.NotNull(ContexteFicheEnseignant.Prochain);
        ContexteFicheEnseignant.Prochain = null;
    }

    [Fact]
    public async Task Selectionner_une_classe_pose_ContexteFicheClasse_et_ferme_avec_la_cle_fiche()
    {
        var vm = await CreerEtChargerAsync(classes: [Classe1]);
        vm.TermeRecherche = "cm2";
        string? cleFermeture = null;
        vm.Rattacher(cle => cleFermeture = cle);

        vm.SelectionnerCommand.Execute(Assert.Single(vm.ResultatsClasses));

        Assert.Equal("classes-fiche", cleFermeture);
        Assert.NotNull(ContexteFicheClasse.Prochain);
        Assert.Equal("CM2 A", ContexteFicheClasse.Prochain!.Nom);
        ContexteFicheClasse.Prochain = null;
    }

    [Fact]
    public async Task Selectionner_un_ecran_ferme_directement_avec_sa_cle_sans_poser_de_contexte()
    {
        var vm = await CreerEtChargerAsync();
        vm.TermeRecherche = "paramètres";
        string? cleFermeture = null;
        vm.Rattacher(cle => cleFermeture = cle);

        vm.SelectionnerCommand.Execute(Assert.Single(vm.ResultatsEcrans));

        Assert.Equal("parametres", cleFermeture);
    }

    [Fact]
    public async Task ValiderPremierResultat_choisit_un_ecran_avant_un_eleve()
    {
        // "e" correspond à la fois à plusieurs écrans et à "Awa Diallo" — la priorité documentée
        // (Écrans avant Élèves/Enseignants/Classes) doit être respectée : la fermeture doit porter
        // la clé du premier écran de ResultatsEcrans, jamais "eleves-fiche".
        var vm = await CreerEtChargerAsync(eleves: [Eleve1]);
        vm.TermeRecherche = "e";
        string? cleFermeture = null;
        vm.Rattacher(cle => cleFermeture = cle);
        Assert.True(vm.ResultatsEcrans.Count > 0, "Le scénario suppose qu'au moins un écran correspond à « e ».");

        vm.ValiderPremierResultatCommand.Execute(null);

        Assert.NotEqual("eleves-fiche", cleFermeture);
        Assert.NotNull(cleFermeture);
    }

    [Fact]
    public async Task ValiderPremierResultat_sans_aucun_resultat_ne_ferme_rien()
    {
        var vm = await CreerEtChargerAsync();
        vm.TermeRecherche = "zzzzz-introuvable";
        var fermetureAppelee = false;
        vm.Rattacher(_ => fermetureAppelee = true);

        vm.ValiderPremierResultatCommand.Execute(null);

        Assert.False(fermetureAppelee);
    }

    [Fact]
    public async Task Annuler_ferme_avec_null()
    {
        var vm = await CreerEtChargerAsync();
        string? resultat = "valeur-initiale-jamais-vue-si-Fermer-passe-bien-null";
        var fermetureAppelee = false;
        vm.Rattacher(cle => { fermetureAppelee = true; resultat = cle; });

        vm.AnnulerCommand.Execute(null);

        Assert.True(fermetureAppelee);
        Assert.Null(resultat);
    }
}
