using System.IO.Compression;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Client.ViewModels.ImportNotes;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Travail 20 : modèle signé, lecture souple des notes, comparaison à la base, écriture en une transaction, annulation exacte.</summary>
[Collection("État applicatif statique séquentiel")]
public class ImportNotesTests : IDisposable
{
    public ImportNotesTests() => SessionUtilisateur.Fermer();
    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly byte[] Cle = SignatureImportNotes.Cle("00112233445566778899aabbccddeeff00112233445566778899aabbccddeeff")!;

    // ----- 20b : une case -----

    [Theory]
    [InlineData("12,5", 12.5)]
    [InlineData("12.5", 12.5)]
    [InlineData(" 14 / 20 ", 14)]
    [InlineData("12.300000000000001", 12.3)]
    public void Une_note_est_lue_avec_souplesse(string brut, double attendu)
    {
        var (statut, valeur, absent, _) = ControleImportNotes.Evaluer(brut, 20, null);

        Assert.Equal(StatutCelluleNotes.Nouvelle, statut);
        Assert.Equal((decimal)attendu, valeur);
        Assert.False(absent);
    }

    [Theory]
    [InlineData("25", "« 25 » dépasse 20.")]
    [InlineData("14/10", "« 14/10 » : cette évaluation est notée sur 20.")]
    [InlineData("quatorze", "« quatorze » n'est pas une note : tapez un nombre, ABS, NN ou DISP.")]
    public void Une_case_fausse_est_en_erreur_avec_un_message_clair(string brut, string message)
    {
        var (statut, _, _, erreur) = ControleImportNotes.Evaluer(brut, 20, null);

        Assert.Equal(StatutCelluleNotes.Erreur, statut);
        Assert.Equal(message, erreur);
    }

    [Fact]
    public void Les_codes_suivent_la_regle_de_la_saisie_a_l_ecran()
    {
        Assert.Equal(StatutCelluleNotes.Vide, ControleImportNotes.Evaluer("  ", 20, null).Statut);
        var abs = ControleImportNotes.Evaluer("abs", 20, null);
        Assert.True(abs.Absent);
        Assert.Null(abs.Valeur);
        // NN ou DISP sans note existante : rien à enregistrer. Sur une note existante : la retire (non noté), donc « différente ».
        Assert.Equal(StatutCelluleNotes.Identique, ControleImportNotes.Evaluer("DISP", 20, null).Statut);
        Assert.Equal(StatutCelluleNotes.Differente, ControleImportNotes.Evaluer("NN", 20, new NoteActuelle(12, false, false)).Statut);
    }

    [Fact]
    public void Note_existante_identique_differente_ou_neutralisee()
    {
        Assert.Equal(StatutCelluleNotes.Identique, ControleImportNotes.Evaluer("12", 20, new NoteActuelle(12, false, false)).Statut);
        Assert.Equal(StatutCelluleNotes.Differente, ControleImportNotes.Evaluer("14", 20, new NoteActuelle(12, false, false)).Statut);
        Assert.Equal(StatutCelluleNotes.Nouvelle, ControleImportNotes.Evaluer("14", 20, new NoteActuelle(null, false, false)).Statut);
        Assert.Equal(StatutCelluleNotes.Ignoree, ControleImportNotes.Evaluer("14", 20, new NoteActuelle(12, false, true)).Statut);
    }

    // ----- 20a : le modèle -----

    private static readonly Guid EvalDevoir = Guid.NewGuid(), EvalCompo = Guid.NewGuid();
    private static readonly EleveImport Awa = new(Guid.NewGuid(), "M1", "DIALLO", "Awa"), Ali = new(Guid.NewGuid(), "M2", "KONÉ", "Ali");

    private static DonneesImportNotes Donnees(string? verrouCompo = null, Dictionary<(Guid, Guid), NoteActuelle>? notes = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "6e A", Guid.NewGuid(), "Trimestre 1",
            [new MatiereImport(Guid.NewGuid(), "Mathématiques", [new EvaluationImport(EvalDevoir, "Devoir 1", 20, null), new EvaluationImport(EvalCompo, "Composition", 20, verrouCompo)])],
            [Awa, Ali], notes ?? []);

    private static ClasseurLu Lire(byte[] fichier) => LecteurTableur.LireClasseur("notes.xlsx", fichier);

    [Fact]
    public void Le_modele_contient_ses_eleves_une_colonne_par_evaluation_et_une_signature_valide()
    {
        var d = Donnees(notes: new() { [(EvalDevoir, Awa.Id)] = new NoteActuelle(12, false, false) });

        var classeur = Lire(ModeleImportNotes.Construire(d, Cle));

        var (entete, erreur) = ControleImportNotes.LireEntete(classeur, Cle);
        Assert.Null(erreur);
        Assert.Equal(d.ClasseId, entete!.ClasseId);
        var feuille = classeur.Feuilles.Single(f => f.Nom == "Mathématiques");
        Assert.Equal([EvalDevoir.ToString(), EvalCompo.ToString()], feuille.Lignes.Single(l => l.FirstOrDefault() == ModeleImportNotes.MarqueIds).Skip(4));
        var eleves = feuille.Lignes.Where(l => l.Length > 0 && Guid.TryParse(l[0], out _)).ToList();
        Assert.Equal([Awa.Id.ToString(), Ali.Id.ToString()], eleves.Select(l => l[0]));
        Assert.Equal("12", eleves[0][4]);
        // Le même fichier rendu tel quel : rien de nouveau, la note pré-remplie est identique.
        var (r, _) = ControleImportNotes.Comparer(classeur, entete, d);
        Assert.All(r!.Cellules, c => Assert.Equal(StatutCelluleNotes.Identique, c.Statut));
    }

    [Fact]
    public void Un_fichier_d_une_autre_ecole_ou_modifie_est_refuse()
    {
        var fichier = ModeleImportNotes.Construire(Donnees(), Cle);
        var autreCle = SignatureImportNotes.Cle("ffeeddccbbaa99887766554433221100ffeeddccbbaa99887766554433221100");
        Assert.Equal(SignatureImportNotes.MessageModifie, ControleImportNotes.LireEntete(Lire(fichier), autreCle).Erreur);

        var bricole = Remplacer(fichier, Ali.Id.ToString(), Guid.NewGuid().ToString());
        Assert.Equal(SignatureImportNotes.MessageModifie, ControleImportNotes.LireEntete(Lire(bricole), Cle).Erreur);
    }

    [Fact]
    public void Un_autre_classeur_n_est_pas_un_modele()
    {
        var erreur = ControleImportNotes.LireEntete(Lire(GenieSoft.Client.ViewModels.ImportClasse.ModeleImportClasse.Construire()), Cle).Erreur;
        Assert.StartsWith("Ce fichier n'est pas un modèle de notes GénieSchool", erreur);
    }

    [Fact]
    public void Lignes_triees_ou_supprimees_acceptees_ligne_ajoutee_et_colonne_verrouillee_ecartees()
    {
        var d = Donnees(verrouCompo: "« Composition » est verrouillée : rouvrez-la dans la saisie pour la modifier.");
        var classeur = Lire(ModeleImportNotes.Construire(d, Cle));
        var (entete, _) = ControleImportNotes.LireEntete(classeur, Cle);
        var feuille = classeur.Feuilles.Single(f => f.Nom == "Mathématiques");
        var ids = feuille.Lignes.Single(l => l.FirstOrDefault() == ModeleImportNotes.MarqueIds);
        // Ali seul (Awa supprimée), une ligne ajoutée à la main sans identifiant.
        string[] ali = [Ali.Id.ToString(), "M2", "KONÉ", "Ali", "15", "18"];
        string[] ajoute = ["", "", "SANOU", "Inès", "11", ""];
        var modifie = new ClasseurLu([new FeuilleLue(feuille.Nom, [ids, ajoute, ali]), classeur.Feuilles.Single(f => f.Nom == ModeleImportNotes.FeuilleTechnique)], null);

        var (r, erreur) = ControleImportNotes.Comparer(modifie, entete!, d);

        Assert.Null(erreur);
        var seule = Assert.Single(r!.Cellules);
        Assert.Equal((Ali.Id, EvalDevoir, 15m), (seule.EleveId, seule.EvaluationId, seule.Valeur!.Value));
        Assert.Contains(r.Ecartes, m => m.Contains("SANOU Inès n'est pas dans la classe 6e A"));
        Assert.Contains(r.Ecartes, m => m.StartsWith("🔒") && m.Contains("Composition"));
    }

    [Fact]
    public void La_rangee_cachee_des_evaluations_touchee_refuse_le_fichier()
    {
        var d = Donnees();
        var classeur = Lire(ModeleImportNotes.Construire(d, Cle));
        var (entete, _) = ControleImportNotes.LireEntete(classeur, Cle);
        var feuille = classeur.Feuilles.Single(f => f.Nom == "Mathématiques");
        var lignes = feuille.Lignes.Select(l => l.FirstOrDefault() == ModeleImportNotes.MarqueIds ? l.Take(5).ToArray() : l).ToList();
        var modifie = new ClasseurLu([new FeuilleLue(feuille.Nom, lignes)], null);

        Assert.Equal(SignatureImportNotes.MessageModifie, ControleImportNotes.Comparer(modifie, entete!, d).Erreur);
    }

    [Fact]
    public void Le_fichier_d_une_autre_classe_est_refuse_avec_la_bonne_consigne()
    {
        var d = Donnees();
        var (entete, _) = ControleImportNotes.LireEntete(Lire(ModeleImportNotes.Construire(d, Cle)), Cle);

        Assert.Equal("Ce fichier est celui de 6e A : choisissez 6e A ou téléchargez le modèle de 5e B.",
            ControleImportNotes.VerifierContexte(entete!, Guid.NewGuid(), "5e B", d.PeriodeId, "Trimestre 1"));
        Assert.Null(ControleImportNotes.VerifierContexte(entete!, d.ClasseId, "6e A", d.PeriodeId, "Trimestre 1"));
    }

    private static byte[] Remplacer(byte[] xlsx, string ancien, string nouveau)
    {
        using var flux = new MemoryStream();
        flux.Write(xlsx);
        using (var zip = new ZipArchive(flux, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entree = zip.Entries.Single(e => e.FullName == "xl/worksheets/sheet2.xml");
            string texte;
            using (var r = new StreamReader(entree.Open())) texte = r.ReadToEnd();
            entree.Delete();
            using var w = new StreamWriter(zip.CreateEntry("xl/worksheets/sheet2.xml").Open());
            w.Write(texte.Replace(ancien, nouveau));
        }
        return flux.ToArray();
    }

    // ----- 20c-20d : écriture et annulation -----

    private sealed record Poste(Guid ClasseId, Guid PeriodeId, Guid Devoir, Guid Eleve1, Guid Eleve2, Guid UtilisateurId);

    private static readonly string[] Droits = [CodesPermission.NoteCreer, CodesPermission.NoteModifier];

    private static async Task<Poste> PreparerAsync()
    {
        await using var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École Notes", Secteur.Prive);
        c.Etablissements.Add(etablissement);
        var statut = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        c.StatutsEleves.Add(statut);
        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        c.AnneesScolaires.Add(annee);
        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        c.NiveauxClasses.Add(niveau);
        var classe = new Classe(etablissement.Id, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        c.Classes.Add(classe);
        var periode = new PeriodeNotation(etablissement.Id, annee.Id, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 15));
        c.PeriodesNotation.Add(periode);
        var statutEns = new StatutEnseignant($"ST{Guid.NewGuid():N}"[..10], "Permanent", systeme: false, etablissement.Id);
        var enseignant = new Enseignant(etablissement.Id, "Halima", "Issoufou", statutEns.Id);
        c.StatutsEnseignants.Add(statutEns);
        c.Enseignants.Add(enseignant);
        var matiere = new Matiere(etablissement.Id, "Maths");
        c.Matieres.Add(matiere);
        var type = new TypeEvaluation($"T{Guid.NewGuid():N}"[..10], "Devoir", false, etablissement.Id);
        c.TypesEvaluation.Add(type);
        var devoir = new Evaluation(etablissement.Id, periode.Id, classe.Id, matiere.Id, enseignant.Id, type.Id, "Devoir 1", new DateTime(2026, 10, 1), 20);
        c.Evaluations.Add(devoir);
        var e1 = new Eleve(etablissement.Id, "N-1", "Awa", "DIALLO", new DateTime(2014, 1, 1), statut.Id);
        var e2 = new Eleve(etablissement.Id, "N-2", "Ali", "KONÉ", new DateTime(2014, 2, 1), statut.Id);
        c.Eleves.AddRange(e1, e2);
        c.Inscriptions.AddRange(new Inscription(etablissement.Id, e1.Id, annee.Id, classe.Id, TypeInscription.Nouvelle),
            new Inscription(etablissement.Id, e2.Id, annee.Id, classe.Id, TypeInscription.Nouvelle));
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Directeur");
        c.Utilisateurs.Add(utilisateur);
        await c.SaveChangesAsync(Ct);
        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Directeur", Droits);
        return new Poste(classe.Id, periode.Id, devoir.Id, e1.Id, e2.Id, utilisateur.Id);
    }

    private static async Task<NoteActuelle?> NoteAsync(Poste p, Guid eleve)
    {
        await using var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var n = await c.Notes.AsNoTracking().FirstOrDefaultAsync(x => x.EvaluationId == p.Devoir && x.EleveId == eleve, Ct);
        return n is null ? null : new NoteActuelle(n.Valeur, n.Absent, n.Neutralisee);
    }

    [Fact]
    public async Task Import_ecrit_les_notes_le_journal_et_le_meme_fichier_deux_fois_ne_change_rien()
    {
        var p = await PreparerAsync();

        var r = await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId,
            [new NoteAImporter(p.Devoir, p.Eleve1, 14, false, null), new NoteAImporter(p.Devoir, p.Eleve2, null, true, null)], "f.xlsx", "abc", 0, Ct);

        Assert.Equal((2, 0), (r.Creees, r.Remplacees));
        Assert.Equal(new NoteActuelle(14, false, false), await NoteAsync(p, p.Eleve1));
        Assert.Equal(new NoteActuelle(null, true, false), await NoteAsync(p, p.Eleve2));
        await using (var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            Assert.Equal(2, await c.JournalAuditNotes.CountAsync(j => j.Motif == ServiceImportNotesLocal.MotifImport && j.EffectuePar == p.UtilisateurId, Ct));
            Assert.True(await c.JournauxAudit.AnyAsync(j => j.TypeEntite == ServiceImportNotesLocal.TypeEntite && j.EntiteId == r.ImportId, Ct));
        }

        // Deuxième import du même fichier : la comparaison ne trouve que des cases identiques.
        var d = await ServiceImportNotesLocal.ChargerAsync(p.ClasseId, p.PeriodeId, null, Ct);
        Assert.Equal(StatutCelluleNotes.Identique, ControleImportNotes.Evaluer("14", 20, d.Notes[(p.Devoir, p.Eleve1)]).Statut);
        Assert.Equal(StatutCelluleNotes.Identique, ControleImportNotes.Evaluer("ABS", 20, d.Notes[(p.Devoir, p.Eleve2)]).Statut);
    }

    [Fact]
    public async Task Une_note_changee_depuis_la_verification_bloque_tout_l_import()
    {
        var p = await PreparerAsync();
        await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId, [new NoteAImporter(p.Devoir, p.Eleve1, 10, false, null)], "a", "a", 0, Ct);

        // L'aperçu croyait la case vide ; elle vaut 10 maintenant.
        var ex = await Assert.ThrowsAsync<DomainException>(() => ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId,
            [new NoteAImporter(p.Devoir, p.Eleve2, 9, false, null), new NoteAImporter(p.Devoir, p.Eleve1, 12, false, null)], "b", "b", 0, Ct));

        Assert.StartsWith("Des notes ont été modifiées depuis la vérification", ex.Message);
        Assert.Null(await NoteAsync(p, p.Eleve2));
    }

    [Fact]
    public async Task Annuler_remet_les_anciennes_valeurs_et_ne_se_fait_qu_une_fois()
    {
        var p = await PreparerAsync();
        await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId, [new NoteAImporter(p.Devoir, p.Eleve1, 12, false, null)], "a", "a", 0, Ct);
        var r = await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId,
            [new NoteAImporter(p.Devoir, p.Eleve1, 14, false, new NoteActuelle(12, false, false)), new NoteAImporter(p.Devoir, p.Eleve2, 8, false, null)], "b", "b", 0, Ct);
        Assert.Equal((1, 1), (r.Creees, r.Remplacees));

        var annulation = await ServiceImportNotesLocal.AnnulerAsync(r.ImportId, Ct);

        Assert.Equal(2, annulation.Remises);
        Assert.Equal(new NoteActuelle(12, false, false), await NoteAsync(p, p.Eleve1));
        Assert.Equal(new NoteActuelle(null, false, false), await NoteAsync(p, p.Eleve2));
        var ex = await Assert.ThrowsAsync<DomainException>(() => ServiceImportNotesLocal.AnnulerAsync(r.ImportId, Ct));
        Assert.Equal("Cet import a déjà été annulé.", ex.Message);
    }

    [Fact]
    public async Task Annuler_est_refuse_quand_l_evaluation_est_verrouillee()
    {
        var p = await PreparerAsync();
        var r = await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId, [new NoteAImporter(p.Devoir, p.Eleve1, 12, false, null)], "a", "a", 0, Ct);
        await using (var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var ev = await c.Evaluations.SingleAsync(e => e.Id == p.Devoir, Ct);
            ev.Soumettre(p.UtilisateurId, DateTime.UtcNow);
            ev.Valider(p.UtilisateurId, DateTime.UtcNow);
            await c.SaveChangesAsync(Ct);
        }

        var ex = await Assert.ThrowsAsync<DomainException>(() => ServiceImportNotesLocal.AnnulerAsync(r.ImportId, Ct));

        Assert.EndsWith("L'import ne peut plus être annulé.", ex.Message);
        Assert.Equal(new NoteActuelle(12, false, false), await NoteAsync(p, p.Eleve1));
        var d = await ServiceImportNotesLocal.ChargerAsync(p.ClasseId, p.PeriodeId, null, Ct);
        Assert.NotNull(d.Matieres.Single().Evaluations.Single().Verrou);
    }

    [Fact]
    public async Task Un_enseignant_qui_n_a_pas_ce_cours_est_refuse_et_rien_n_est_ecrit()
    {
        var p = await PreparerAsync();
        SessionUtilisateur.Ouvrir(null, p.UtilisateurId, "Enseignant", Droits, estEnseignant: true);

        await Assert.ThrowsAsync<DomainException>(() => ServiceImportNotesLocal.ChargerAsync(p.ClasseId, p.PeriodeId, null, Ct));
        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId, [new NoteAImporter(p.Devoir, p.Eleve1, 12, false, null)], "a", "a", 0, Ct));

        Assert.Equal(GenieSoft.Domain.Regles.PerimetreEnseignant.MessageHorsCours, ex.Message);
        Assert.Null(await NoteAsync(p, p.Eleve1));
    }

    [Fact]
    public async Task Assistant_garde_l_ancienne_note_par_defaut_puis_remplace_apres_confirmation_et_annule()
    {
        var p = await PreparerAsync();
        await ServiceImportNotesLocal.ImporterAsync(p.ClasseId, p.PeriodeId, [new NoteAImporter(p.Devoir, p.Eleve1, 12, false, null)], "a", "a", 0, Ct);
        await using (var c = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var matiere = await c.Evaluations.Where(e => e.Id == p.Devoir).Select(e => e.MatiereId).SingleAsync(Ct);
            var vm = new ImporterNotesViewModel(p.ClasseId, "6e A", p.PeriodeId, "Trimestre 1", matiere, "Maths", peutToutesMatieres: true);
            await vm.Chargement;
            var modele = await vm.ConstruireModeleAsync();
            Assert.NotNull(modele);
            Assert.EndsWith(".xlsx", modele.Value.Nom);

            // Entre-temps, quelqu'un corrige la note à 10 dans la saisie : le modèle (12) est maintenant différent.
            var note = await c.Notes.SingleAsync(n => n.EvaluationId == p.Devoir && n.EleveId == p.Eleve1, Ct);
            note.Modifier(10, false, p.UtilisateurId, DateTime.UtcNow);
            await c.SaveChangesAsync(Ct);

            await vm.ChargerFichierAsync(modele.Value.Nom, modele.Value.Contenu);

            Assert.Null(vm.Message);
            Assert.Equal(1, vm.NombreDifferentes);
            Assert.Equal(0, vm.NombreAEcrire);
            vm.DemanderRemplacementTotalCommand.Execute(null);
            vm.NombreTape = "2";
            vm.ConfirmerRemplacementTotalCommand.Execute(null);
            Assert.Equal(0, vm.NombreAEcrire);
            vm.NombreTape = "1";
            vm.ConfirmerRemplacementTotalCommand.Execute(null);
            Assert.Equal(1, vm.NombreAEcrire);

            await vm.EnregistrerCommand.ExecuteAsync(null);
            Assert.True(vm.EstEtapeTermine, vm.Message);
            Assert.Equal(new NoteActuelle(12, false, false), await NoteAsync(p, p.Eleve1));

            await vm.AnnulerImportCommand.ExecuteAsync(null);
            Assert.Equal(new NoteActuelle(10, false, false), await NoteAsync(p, p.Eleve1));
        }
    }
}
