using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Changement de classe en cours d'année (RAPPORT.md §223) : la même inscription change de classe ; les notes restent ; les frais
/// suivent le niveau quand ils ne sont pas encore payés ; classe complète, motif vide et compte sans droit sont refusés.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceChangementClasseLocalTests : IDisposable
{
    public ServiceChangementClasseLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceChangementClasseLocal Service = new();

    /// <summary>L'administration : elle consulte et modifie les frais. Le secrétariat n'a que le droit de changer de classe.</summary>
    private static readonly string[] Administration =
        [CodesPermission.InscriptionChangerClasse, CodesPermission.EcheancierConsulter, CodesPermission.EcheancierModifier];

    private sealed record Monde(Guid EleveId, Guid InscriptionId, Guid ClasseMemeNiveau, Guid ClasseAutreNiveau, Guid ClassePleine, Guid FraisId,
        Guid ClasseActuelle, Guid Trimestre);

    /// <summary>Awa Kader en 4e A (scolarité 4e : 100 000 F, <paramref name="paye"/> déjà payé, 2 notes). 4e B (même niveau), 3e A (scolarité
    /// 3e : 125 000 F) et 4e C (complète) sont proposées.</summary>
    private static async Task<Monde> PreparerAsync(decimal paye = 0m, params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var ecole = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var utilisateur = new Utilisateur(ecole.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var debut = new DateTime(DateTime.Today.Year - (DateTime.Today.Month < 9 ? 1 : 0), 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var annee = new AnneeScolaire(ecole.Id, $"{debut.Year}-{debut.Year + 1}", debut, debut.AddMonths(10));
        var quatrieme = new NiveauClasse(ecole.Id, "4e", Cycle.College);
        var troisieme = new NiveauClasse(ecole.Id, "3e", Cycle.College);
        Classe NouvelleClasse(string nom, NiveauClasse niveau, int? capacite = null) =>
            new(ecole.Id, nom, niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General, capacite: capacite);
        var a = NouvelleClasse("4e A", quatrieme);
        var b = NouvelleClasse("4e B", quatrieme);
        var troisiemeA = NouvelleClasse("3e A", troisieme);
        var pleine = NouvelleClasse("4e C", quatrieme, capacite: 1);
        var naissance = new DateTime(2012, 4, 9, 0, 0, 0, DateTimeKind.Utc);
        var awa = new Eleve(ecole.Id, "0152", "Awa", "Kader", naissance, statut.Id);
        var occupant = new Eleve(ecole.Id, "0153", "Moussa", "Traoré", naissance, statut.Id);
        var inscription = new Inscription(ecole.Id, awa.Id, annee.Id, a.Id, TypeInscription.Nouvelle);

        var scolarite = new TypeFrais($"Scolarité {Guid.NewGuid():N}"[..20], null, obligatoire: true, recurrent: false, null, false, ecole.Id);
        var periode = new PeriodeFrais($"AN{Guid.NewGuid():N}"[..10], "Année", false, ecole.Id);
        var frais = new Echeancier(ecole.Id, awa.Id, scolarite.Id, periode.Id, annee.Id, 100_000m, null,
            id: Echeancier.IdentifiantPour(ecole.Id, awa.Id, scolarite.Id, periode.Id, annee.Id, typeAnnuel: true));
        if (paye > 0m) frais.AppliquerPaiement(paye, DateTime.UtcNow);

        var statutEnseignant = new StatutEnseignant($"P{Guid.NewGuid():N}"[..10], "Permanent", false, ecole.Id);
        var enseignant = new Enseignant(ecole.Id, "Halima", "Issoufou", statutEnseignant.Id, $"E{Guid.NewGuid():N}"[..8]);
        var trimestre = new PeriodeNotation(ecole.Id, annee.Id, "Trimestre 1", debut, debut.AddMonths(3));
        var matiere = new Matiere(ecole.Id, "Mathématiques");
        var type = new TypeEvaluation($"D{Guid.NewGuid():N}"[..8], "Devoir", false, ecole.Id);
        var devoir = new Evaluation(ecole.Id, trimestre.Id, a.Id, matiere.Id, enseignant.Id, type.Id, "Devoir 1", debut.AddDays(30), 20m, 1m);
        var interro = new Evaluation(ecole.Id, trimestre.Id, a.Id, matiere.Id, enseignant.Id, type.Id, "Interrogation", debut.AddDays(40), 20m, 1m);

        contexte.Etablissements.Add(ecole);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.AddRange(statut, annee, quatrieme, troisieme, a, b, troisiemeA, pleine, awa, occupant, inscription,
            new Inscription(ecole.Id, occupant.Id, annee.Id, pleine.Id, TypeInscription.Nouvelle),
            scolarite, periode, frais,
            new GrilleTarifaire(ecole.Id, scolarite.Id, periode.Id, Secteur.Prive, TypeEnseignement.General, 100_000m, quatrieme.Id),
            new GrilleTarifaire(ecole.Id, scolarite.Id, periode.Id, Secteur.Prive, TypeEnseignement.General, 125_000m, troisieme.Id),
            statutEnseignant, enseignant, trimestre, matiere, type, devoir, interro,
            new Note(ecole.Id, devoir.Id, awa.Id, 12m), new Note(ecole.Id, interro.Id, awa.Id, 14m),
            new CoefficientMatiere(ecole.Id, matiere.Id, quatrieme.Id, annee.Id, 1m));
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(ecole.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", permissions);
        return new Monde(awa.Id, inscription.Id, b.Id, troisiemeA.Id, pleine.Id, frais.Id, a.Id, trimestre.Id);
    }

    [Fact]
    public async Task Dans_le_meme_niveau_la_meme_inscription_change_de_classe_sans_toucher_aux_frais()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse); // le secrétariat

        var resultat = await Service.ChangerAsync(m.EleveId, m.ClasseMemeNiveau, "Rapprochement avec sa fratrie", Ct);

        Assert.Equal(("Awa Kader", "4e A", "4e B", true, 2), (resultat.Eleve, resultat.ClasseActuelle, resultat.ClasseCible, resultat.MemeNiveau, resultat.NotesNonDeplacees));
        Assert.Empty(resultat.NotesNonComptees); // même niveau : ses 2 notes de Mathématiques comptent en 4e B
        Assert.Equal(((decimal?)null, (decimal?)null), (resultat.ResteAPayerAvant, resultat.ResteAPayerApres)); // il ne voit pas les frais : pas de faux « 0 »
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var inscription = Assert.Single(await contexte.Inscriptions.AsNoTracking().Where(i => i.EleveId == m.EleveId).ToListAsync(Ct));
        Assert.Equal((m.InscriptionId, m.ClasseMemeNiveau), (inscription.Id, inscription.ClasseId));
        var frais = Assert.Single(await contexte.Echeanciers.AsNoTracking().Where(f => f.EleveId == m.EleveId).ToListAsync(Ct));
        Assert.Equal(100_000m, frais.MontantTotal);
        Assert.Contains(await contexte.JournauxAudit.AsNoTracking().Where(j => j.EntiteId == m.InscriptionId).ToListAsync(Ct),
            j => j.NouvellesValeurs!.Contains("Rapprochement avec sa fratrie") && j.AnciennesValeurs!.Contains("4e A"));
    }

    [Fact]
    public async Task Vers_un_autre_niveau_un_frais_pas_encore_paye_passe_au_nouveau_tarif()
    {
        var m = await PreparerAsync(permissions: Administration);

        var apercu = await Service.ApercuAsync(m.EleveId, m.ClasseAutreNiveau, Ct);
        var resultat = await Service.ChangerAsync(m.EleveId, m.ClasseAutreNiveau, "Erreur d'orientation", Ct);

        Assert.Equal((false, 100_000m, 125_000m), (apercu.MemeNiveau, apercu.ResteAPayerAvant, apercu.ResteAPayerApres));
        Assert.Equal(("Mathématiques", 2), Assert.Single(apercu.NotesNonComptees)); // la 3e n'a pas de coefficient de Mathématiques
        Assert.Equal((apercu.ResteAPayerApres, apercu.NotesNonDeplacees), (resultat.ResteAPayerApres, resultat.NotesNonDeplacees)); // l'aperçu annonce ce qui est appliqué
        Assert.Empty(resultat.FraisAAjuster);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(125_000m, (await contexte.Echeanciers.AsNoTracking().SingleAsync(f => f.Id == m.FraisId, Ct)).MontantTotal);
    }

    [Fact]
    public async Task Un_frais_deja_paye_garde_son_montant_et_est_signale_a_ajuster()
    {
        var m = await PreparerAsync(40_000m, Administration);

        var resultat = await Service.ChangerAsync(m.EleveId, m.ClasseAutreNiveau, "Erreur d'orientation", Ct);

        Assert.Equal(60_000m, resultat.ResteAPayerApres);
        Assert.EndsWith($" : {Echeancier.Fcfa(100_000m)}, déjà payé en partie, nouveau tarif {Echeancier.Fcfa(125_000m)}", Assert.Single(resultat.FraisAAjuster));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var frais = await contexte.Echeanciers.AsNoTracking().SingleAsync(f => f.Id == m.FraisId, Ct);
        Assert.Equal((100_000m, 40_000m), (frais.MontantTotal, frais.MontantPaye));
    }

    [Fact]
    public async Task Une_reduction_plus_grande_que_le_nouveau_tarif_est_signalee_comme_telle()
    {
        var m = await PreparerAsync(permissions: Administration);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var niveau = (await contexte.Classes.SingleAsync(c => c.Id == m.ClasseAutreNiveau, Ct)).NiveauClasseId;
            (await contexte.GrillesTarifaires.SingleAsync(g => g.NiveauClasseId == niveau, Ct)).Modifier(50_000m, DateTime.UtcNow);
            (await contexte.Echeanciers.SingleAsync(f => f.Id == m.FraisId, Ct)).AccorderReduction(60_000m, null, "Bourse", DateTime.UtcNow);
            await contexte.SaveChangesAsync(Ct);
        }

        var apercu = await Service.ApercuAsync(m.EleveId, m.ClasseAutreNiveau, Ct);

        Assert.EndsWith($" : {Echeancier.Fcfa(100_000m)}, réduction plus grande que le nouveau tarif ({Echeancier.Fcfa(50_000m)})", Assert.Single(apercu.FraisAAjuster));
    }

    /// <summary>RAPPORT.md §224 : après le changement, les notes d'Awa en 4e A (12 et 14) comptent au bulletin de 4e B, avec la même
    /// moyenne qu'avant, moyenne annuelle comprise (un seul trimestre) ; la 4e A ne la compte plus.</summary>
    [Fact]
    public async Task Apres_le_changement_les_notes_de_l_ancienne_classe_comptent_au_bulletin_de_la_nouvelle()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse);
        var bulletin = ConteneurApplication.Fournisseur.GetRequiredService<IServiceApercuBulletin>();
        Task<ApercuBulletinClasse> CalculerAsync(Guid classeId) => bulletin.CalculerAsync(classeId, m.Trimestre, Ct, inclureNonValidees: true);
        var avant = (await CalculerAsync(m.ClasseActuelle)).Resultat.Eleve(m.EleveId)?.MoyenneGenerale;

        await Service.ChangerAsync(m.EleveId, m.ClasseMemeNiveau, "Rééquilibrage des effectifs", Ct);

        var nouvelle = await CalculerAsync(m.ClasseMemeNiveau);
        Assert.Equal(13m, avant);
        Assert.Equal((avant, avant), (nouvelle.Resultat.Eleve(m.EleveId)?.MoyenneGenerale, nouvelle.MoyennesAnnuelles[m.EleveId]));
        Assert.Null((await CalculerAsync(m.ClasseActuelle)).Resultat.Eleve(m.EleveId));
        // Le détail de l'écran Notes dit d'où viennent ces notes.
        var libelles = nouvelle.Resultat.Eleve(m.EleveId)!.Lignes.SelectMany(l => l.Decomposition ?? []).SelectMany(c => c.Notes).Select(n => n.Libelle);
        Assert.Equal(new[] { "Devoir 1 (4e A)", "Interrogation (4e A)" }, libelles.Order());
    }

    [Fact]
    public async Task L_apercu_n_enregistre_rien()
    {
        var m = await PreparerAsync(permissions: Administration);

        await Service.ApercuAsync(m.EleveId, m.ClasseAutreNiveau, Ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.NotEqual(m.ClasseAutreNiveau, (await contexte.Inscriptions.AsNoTracking().SingleAsync(i => i.Id == m.InscriptionId, Ct)).ClasseId);
        Assert.Equal(100_000m, (await contexte.Echeanciers.AsNoTracking().SingleAsync(f => f.Id == m.FraisId, Ct)).MontantTotal);
    }

    [Fact]
    public async Task Un_compte_qui_ne_gere_pas_les_frais_ne_change_pas_l_eleve_de_niveau()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse); // le secrétariat : les frais ne sont pas sur son poste

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerAsync(m.EleveId, m.ClasseAutreNiveau, "Erreur d'orientation", Ct));

        Assert.Equal("La classe 3e A n'est pas du même niveau que 4e A : les frais de l'élève changent, et ce compte ne gère pas les frais. "
                     + "Demandez à l'administration de faire ce changement.", ex.Message);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.NotEqual(m.ClasseAutreNiveau, (await contexte.Inscriptions.AsNoTracking().SingleAsync(i => i.Id == m.InscriptionId, Ct)).ClasseId);
        Assert.Equal(100_000m, Assert.Single(await contexte.Echeanciers.AsNoTracking().Where(f => f.EleveId == m.EleveId).ToListAsync(Ct)).MontantTotal);
    }

    [Fact]
    public async Task Les_classes_proposees_sont_celles_de_l_annee_sauf_la_sienne_et_une_classe_pleine_est_marquee()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse);

        var classes = await Service.ClassesPossiblesAsync(m.EleveId, Ct);

        Assert.Equal(["3e A", "4e B", "4e C"], classes.Select(c => c.Nom).ToArray());
        var pleine = classes.Single(c => c.Nom == "4e C");
        Assert.True(pleine.Complete);
        Assert.Equal("1 / 1", pleine.TexteEffectif);
    }

    [Fact]
    public async Task Une_classe_complete_est_refusee_avec_un_message_clair()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse);

        var ex = await Assert.ThrowsAsync<DomainException>(() => Service.ChangerAsync(m.EleveId, m.ClassePleine, "Demande des parents", Ct));

        Assert.Equal("La classe 4e C est complète (1 / 1) : choisissez une autre classe ou augmentez sa capacité.", ex.Message);
    }

    [Fact]
    public async Task Le_motif_est_obligatoire_et_le_droit_aussi()
    {
        var m = await PreparerAsync(permissions: CodesPermission.InscriptionChangerClasse);
        Assert.Equal(ServiceChangementClasseLocal.MessageMotifObligatoire,
            (await Assert.ThrowsAsync<DomainException>(() => Service.ChangerAsync(m.EleveId, m.ClasseMemeNiveau, "  ", Ct))).Message);

        var sansDroit = await PreparerAsync(permissions: CodesPermission.InscriptionCreer);
        await Assert.ThrowsAnyAsync<Exception>(() => Service.ChangerAsync(sansDroit.EleveId, sansDroit.ClasseMemeNiveau, "Motif", Ct));
    }
}
