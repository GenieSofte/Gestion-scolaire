using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.ViewModels.ImportClasse;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 19b-19d : contrôles des lignes, écriture en une transaction, annulation.</summary>
[Collection("État applicatif statique séquentiel")]
public class ImportClasseTests : IDisposable
{
    public ImportClasseTests() => SessionUtilisateur.Fermer();
    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly DateTime Aujourdhui = new(2026, 12, 6);
    private static readonly string[] Droits = [CodesPermission.EleveCreer, CodesPermission.InscriptionCreer, CodesPermission.EleveChangerStatut];

    private static IReadOnlyList<LigneImportClasse> Controler(string[][] lignes, IReadOnlyCollection<EleveExistantImport>? existants = null, bool auto = false) =>
        ControleImportClasse.Controler(lignes, 0, ColonnesImport.Detecter(lignes, 0), existants ?? [], auto, Aujourdhui);

    private static readonly string[] Entete = ["Matricule", "Nom", "Prénom", "Sexe", "Date de naissance", "Téléphone du parent"];

    // ----- 19b : contrôles -----

    [Fact]
    public void Une_ligne_complete_est_prete_et_les_variantes_du_sexe_sont_comprises()
    {
        var r = Controler([Entete, ["M1", "DIALLO", "Awa", "fille", "03/04/2014", "90 00 00 01"], ["M2", "KONÉ", "Ali", "G", "2014-05-06", ""]]);

        Assert.All(r, l => Assert.Equal(StatutLigneImport.Pret, l.Statut));
        Assert.Equal(["Féminin", "Masculin"], r.Select(l => l.Sexe));
        Assert.Equal("90000001", r[0].TelephoneTuteur);
    }

    [Fact]
    public void Une_ligne_sans_nom_est_a_corriger_avec_la_raison()
    {
        var r = Controler([Entete, ["M1", "", "Awa", "F", "03/04/2014", ""]]);

        Assert.Equal(StatutLigneImport.ACorriger, r[0].Statut);
        Assert.Contains("Nom manquant", r[0].Raison);
        Assert.False(r[0].SeraCree);
    }

    [Fact]
    public void Le_meme_eleve_deux_fois_dans_le_fichier_met_la_deuxieme_ligne_en_erreur()
    {
        var r = Controler([Entete, ["", "DIALLO", "Awa", "F", "03/04/2014", ""], ["", "Diallo", "awa", "F", "03/04/2014", ""]], auto: true);

        Assert.Equal(StatutLigneImport.Pret, r[0].Statut);
        Assert.Contains("Même élève que ligne 2", r[1].Raison);
    }

    [Fact]
    public void Un_doublon_en_base_est_a_verifier_et_ignore_par_defaut()
    {
        var r = Controler([Entete, ["M9", "DIALLO", "Awa", "F", "03/04/2014", ""]], [new EleveExistantImport("X1", "Diallo", "Awa", new DateTime(2014, 4, 3))]);

        Assert.Equal(StatutLigneImport.AVerifier, r[0].Statut);
        Assert.Equal(DecisionLigneImport.Ignorer, r[0].Decision);
        Assert.False(r[0].SeraCree);
        Assert.True((r[0] with { Decision = DecisionLigneImport.Creer }).SeraCree);
    }

    [Fact]
    public void Un_telephone_illisible_avertit_sans_bloquer_et_une_ligne_sans_matricule_est_acceptee_en_numerotation_manuelle()
    {
        var r = Controler([Entete, ["M1", "A", "B", "F", "03/04/2014", "9OOO"], ["", "C", "D", "M", "03/04/2014", ""]]);

        Assert.Equal(StatutLigneImport.AVerifier, r[0].Statut);
        Assert.Null(r[0].TelephoneTuteur);
        Assert.DoesNotContain("Matricule", r[1].Raison ?? ""); // §221 : facultatif
    }

    // ----- 19c-19d : écriture et annulation -----

    private sealed record Poste(Guid EtablissementId, Guid ClasseId);

    private static async Task<Poste> PreparerAsync(int? capacite = null)
    {
        await using var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École Import", Secteur.Prive);
        c.Etablissements.Add(etablissement);
        c.StatutsEleves.Add(new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true));
        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        c.AnneesScolaires.Add(annee);
        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        c.NiveauxClasses.Add(niveau);
        var classe = new Classe(etablissement.Id, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General, capacite: capacite);
        c.Classes.Add(classe);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Directeur");
        c.Utilisateurs.Add(utilisateur);
        await c.SaveChangesAsync(Ct);
        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Directeur", Droits);
        return new Poste(etablissement.Id, classe.Id);
    }

    private static IReadOnlyList<LigneImportClasse> Fratrie() => Controler([Entete,
        [$"I{Guid.NewGuid():N}"[..10], "DIALLO", "Awa", "F", "03/04/2014", "+227 90 00 00 01"],
        [$"I{Guid.NewGuid():N}"[..10], "DIALLO", "Moussa", "M", "05/06/2016", "+227 90 00 00 01"],
        [$"I{Guid.NewGuid():N}"[..10], "KONÉ", "Ali", "M", "07/08/2014", ""]]);

    [Fact]
    public async Task Importer_cree_eleves_inscriptions_et_un_seul_parent_pour_la_fratrie()
    {
        var poste = await PreparerAsync();

        var r = await ServiceImportClasseLocal.ImporterAsync(poste.ClasseId, Fratrie(), sansFrais: true, false, "6eA.xlsx", "abc", Ct);

        Assert.Equal(3, r.Crees);
        Assert.Equal(1, r.Parents);
        await using var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(3, await c.Inscriptions.CountAsync(i => i.ClasseId == poste.ClasseId, Ct));
        Assert.Equal(2, await c.ElevesTuteurs.CountAsync(l => l.EtablissementId == poste.EtablissementId, Ct));
    }

    [Fact]
    public async Task Classe_trop_petite_refuse_tout_et_n_ecrit_rien()
    {
        var poste = await PreparerAsync(capacite: 2);

        var ex = await Assert.ThrowsAsync<DomainException>(() => ServiceImportClasseLocal.ImporterAsync(poste.ClasseId, Fratrie(), true, false, "f.xlsx", "x", Ct));

        Assert.Contains("complète", ex.Message);
        await using var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(0, await c.Eleves.CountAsync(e => e.EtablissementId == poste.EtablissementId, Ct));
    }

    [Fact]
    public async Task Sans_le_droit_de_creer_l_import_est_refuse()
    {
        var poste = await PreparerAsync();
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Comptable", [CodesPermission.InscriptionCreer]);

        await Assert.ThrowsAnyAsync<Exception>(() => ServiceImportClasseLocal.ImporterAsync(poste.ClasseId, Fratrie(), true, false, "f.xlsx", "x", Ct));
    }

    [Fact]
    public async Task Annuler_retire_exactement_l_import_sauf_l_eleve_qui_a_deja_paye()
    {
        var poste = await PreparerAsync();
        var r = await ServiceImportClasseLocal.ImporterAsync(poste.ClasseId, Fratrie(), true, false, "f.xlsx", "x", Ct);
        await using (var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var ali = await c.Eleves.SingleAsync(e => e.EtablissementId == poste.EtablissementId && e.Prenom == "Ali", Ct);
            var mode = new ModePaiement($"ES{Guid.NewGuid():N}"[..8], "Espèces", false, poste.EtablissementId);
            c.ModesPaiement.Add(mode);
            c.Paiements.Add(new Paiement(poste.EtablissementId, ali.Id, Guid.NewGuid(), 5000m, new DateTime(2026, 11, 2), mode.Id, null, null));
            await c.SaveChangesAsync(Ct);
        }

        var a = await ServiceImportClasseLocal.AnnulerAsync(r.ImportId, Ct);

        Assert.Equal(2, a.Annules);
        Assert.Contains("KONÉ Ali : a déjà un paiement", a.Bloques);
        await using var lecture = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(["Ali"], await lecture.Eleves.Where(e => e.EtablissementId == poste.EtablissementId && !e.EstSupprime).Select(e => e.Prenom).ToListAsync(Ct));
        await Assert.ThrowsAsync<DomainException>(() => ServiceImportClasseLocal.AnnulerAsync(r.ImportId, Ct));
    }

    // ----- Assistant : parcours complet -----

    private static byte[] Csv(params string[] lignes) => System.Text.Encoding.UTF8.GetBytes(string.Join("\n", lignes));

    private static async Task<ImporterClasseViewModel> AssistantAsync(Poste poste)
    {
        var vm = new ImporterClasseViewModel(new ServiceClassesLocal(), new ServiceElevesLocal(), null);
        for (var i = 0; i < 50 && vm.Classes.Count == 0; i++) await Task.Delay(20, Ct);
        vm.ClasseChoisie = vm.Classes.Single(c => c.Id == poste.ClasseId);
        return vm;
    }

    [Fact]
    public async Task Assistant_saute_les_colonnes_si_tout_est_reconnu_corrige_sur_place_puis_cree()
    {
        var poste = await PreparerAsync();
        var vm = await AssistantAsync(poste);

        vm.ChargerFichier("6eA.csv", Csv("Matricule;Nom;Prénom;Sexe;Date de naissance", $"{Guid.NewGuid():N};DIALLO;Awa;F;03/04/2014", $"{Guid.NewGuid():N};;Ali;M;07/08/2014"));

        Assert.True(vm.EstEtapeVerification);
        Assert.NotNull(vm.NoteColonnes);
        Assert.Equal(1, vm.NombrePrets);
        var aCorriger = Assert.Single(vm.LignesVisibles);
        aCorriger.Nom = "KONÉ";
        Assert.Equal(2, vm.NombrePrets);
        Assert.Equal("Créer 2 élèves dans 6e A", vm.TexteBoutonCreer);

        vm.SansFrais = true;
        await vm.CreerCommand.ExecuteAsync(null);

        Assert.True(vm.EstEtapeTermine, vm.Message);
        Assert.StartsWith("2 élèves ajoutés à 6e A", vm.MessageSucces);
        Assert.True(vm.PeutAnnulerImport);
    }

    [Fact]
    public async Task Assistant_demande_les_colonnes_quand_un_entete_est_inconnu_et_exige_nom_et_prenom()
    {
        var poste = await PreparerAsync();
        var vm = await AssistantAsync(poste);

        vm.ChargerFichier("f.csv", Csv("Nom;Prénom;Observations", "DIALLO;Awa;RAS"));
        Assert.True(vm.EstEtapeColonnes);
        vm.Colonnes[1].Champ = ChampImport.Ignorer;
        vm.ValiderColonnesCommand.Execute(null);

        Assert.True(vm.EstEtapeColonnes);
        Assert.Contains("prénom", vm.Message);
    }

    [Fact]
    public void Lignes_non_importees_gardent_les_cellules_d_origine_et_neutralisent_les_formules()
    {
        var vm = new ImporterClasseViewModel(new ServiceClassesLocal(), new ServiceElevesLocal(), null);
        vm.ClasseChoisie = new ClasseApiDto(Guid.NewGuid(), "6e A", Guid.NewGuid(), null, Guid.NewGuid(), null, CycleApi.College, TypeEnseignementApi.General, null);

        vm.ChargerFichier("f.csv", Csv("Nom;Prénom;Sexe;Date de naissance", "=HYPERLINK(1);Awa;F;"));
        var csv = System.Text.Encoding.UTF8.GetString(vm.ConstruireLignesNonImportees());

        Assert.Contains("'=HYPERLINK(1)", csv);
        Assert.Contains("Date de naissance manquante", csv);
    }
}
