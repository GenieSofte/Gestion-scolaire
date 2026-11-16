using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Common;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class PousserChangementsHandlerJournalisationTests
{
    private readonly PostgreSqlFixture _fixture;

    public PousserChangementsHandlerJournalisationTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private GenieSoftDbContext CreerContexteAvecIntercepteurs() =>
        new(new DbContextOptionsBuilder<GenieSoftDbContext>()
            .UseNpgsql(_fixture.ChaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor())
            .Options);

    private static JsonElement VersJsonElement(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public async Task Handle_ne_produit_qu_une_seule_ligne_ChangementServeur_par_changement_pousse()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        var statut = new StatutEleve("ACTIF-JOURNAL", "Actif", systeme: false, etablissement.Id);
        contexteEtablissement.StatutsEleves.Add(statut);
        await contexteEtablissement.SaveChangesAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfJournalAuditRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var enregistrementId = Guid.NewGuid();
        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), "eleve", enregistrementId, "Creation",
            new Dictionary<string, JsonElement>
            {
                [nameof(Eleve.EtablissementId)] = VersJsonElement(etablissement.Id),
                [nameof(Eleve.NumeroMatricule)] = VersJsonElement("NE-JOURNAL-TEST"),
                [nameof(Eleve.Prenom)] = VersJsonElement("Test"),
                [nameof(Eleve.Nom)] = VersJsonElement("Journal"),
                [nameof(Eleve.DateNaissance)] = VersJsonElement(new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
                [nameof(Eleve.StatutEleveId)] = VersJsonElement(statut.Id),
            },
            new Dictionary<string, DateTime>
            {
                [nameof(Eleve.EtablissementId)] = DateTime.UtcNow,
                [nameof(Eleve.NumeroMatricule)] = DateTime.UtcNow,
                [nameof(Eleve.Prenom)] = DateTime.UtcNow,
                [nameof(Eleve.Nom)] = DateTime.UtcNow,
                [nameof(Eleve.DateNaissance)] = DateTime.UtcNow,
                [nameof(Eleve.StatutEleveId)] = DateTime.UtcNow,
            });

        var commande = new PousserChangementsCommand(etablissement.Id, Guid.NewGuid(), [changement], Permissions: ["eleve.creer"]);
        await handler.Handle(commande, CancellationToken.None);

        await using var contexteLecture = _fixture.CreerContexte();
        var nombreDeChangements = await contexteLecture.ChangementsServeur
            .CountAsync(c => c.EnregistrementId == enregistrementId);

        Assert.Equal(1, nombreDeChangements);
    }

    private sealed record Seed(Guid EtablissementId, Guid EleveId, Guid EcheancierId, Guid ModePaiementId, Guid UtilisateurId);

    private async Task<Seed> SemerDonneesFinancieresAsync()
    {
        await using var contexteEtablissement = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        contexteEtablissement.Etablissements.Add(etablissement);
        var statut = new StatutEleve("ACTIF-AUDIT-" + Guid.NewGuid().ToString("N")[..8], "Actif", systeme: false, etablissement.Id);
        contexteEtablissement.StatutsEleves.Add(statut);
        var eleve = new Eleve(etablissement.Id, "NE-AUDIT-" + Guid.NewGuid().ToString("N")[..8], "Test", "Audit", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        contexteEtablissement.Eleves.Add(eleve);
        var typeFrais = new TypeFrais("Scolarité", null, obligatoire: true, recurrent: false, montantDefaut: null, systeme: false, etablissement.Id);
        contexteEtablissement.TypesFrais.Add(typeFrais);
        var periodeFrais = new PeriodeFrais("ANNEE-AUDIT", "Année", systeme: false, etablissement.Id);
        contexteEtablissement.PeriodesFrais.Add(periodeFrais);
        var echeancier = new Echeancier(etablissement.Id, eleve.Id, typeFrais.Id, periodeFrais.Id, Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        contexteEtablissement.Echeanciers.Add(echeancier);
        var modePaiement = new ModePaiement("ESPECES-AUDIT", "Espèces", systeme: false, etablissement.Id);
        contexteEtablissement.ModesPaiement.Add(modePaiement);
        var utilisateur = new Utilisateur(etablissement.Id, "u.audit." + Guid.NewGuid().ToString("N")[..8], "hash", "Utilisateur Audit");
        contexteEtablissement.Utilisateurs.Add(utilisateur);
        await contexteEtablissement.SaveChangesAsync();

        return new Seed(etablissement.Id, eleve.Id, echeancier.Id, modePaiement.Id, utilisateur.Id);
    }

    private static ChangementEntrantDto CreationPaiement(Guid enregistrementId, Guid eleveId, Guid echeancierId, Guid modePaiementId, decimal montant, Guid? enregistrePar) => new(
        Guid.NewGuid(), "paiement", enregistrementId, "Creation",
        new Dictionary<string, JsonElement>
        {
            [nameof(Paiement.EleveId)] = VersJsonElement(eleveId),
            [nameof(Paiement.EcheancierId)] = VersJsonElement(echeancierId),
            [nameof(Paiement.Montant)] = VersJsonElement(montant),
            [nameof(Paiement.ModePaiementId)] = VersJsonElement(modePaiementId),
            [nameof(Paiement.DatePaiement)] = VersJsonElement(DateTime.UtcNow),
            [nameof(Paiement.EnregistrePar)] = VersJsonElement(enregistrePar),
        },
        new Dictionary<string, DateTime>
        {
            [nameof(Paiement.EleveId)] = DateTime.UtcNow,
            [nameof(Paiement.EcheancierId)] = DateTime.UtcNow,
            [nameof(Paiement.Montant)] = DateTime.UtcNow,
            [nameof(Paiement.ModePaiementId)] = DateTime.UtcNow,
            [nameof(Paiement.DatePaiement)] = DateTime.UtcNow,
            [nameof(Paiement.EnregistrePar)] = DateTime.UtcNow,
        });

    /// <summary>
    /// Preuve concrète, contre un vrai contexte EF/Postgres, que le hook
    /// d'audit du push (angle mort de la synchro, section 7 de la
    /// conception) écrit réellement une ligne journal_audit pour un paiement
    /// créé hors ligne, avec le bon module/action/entité/utilisateur — pas
    /// seulement une vérification d'appel sur un mock.
    /// </summary>
    [Fact]
    public async Task Handle_push_creation_paiement_ecrit_une_ligne_journal_audit()
    {
        var seed = await SemerDonneesFinancieresAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfJournalAuditRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var enregistrementId = Guid.NewGuid();
        var changement = CreationPaiement(enregistrementId, seed.EleveId, seed.EcheancierId, seed.ModePaiementId, 15000m, seed.UtilisateurId);
        var commande = new PousserChangementsCommand(seed.EtablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);
        Assert.Equal("Applique", resultats[0].Statut);

        await using var contexteLecture = _fixture.CreerContexte();
        var lignes = await contexteLecture.JournauxAudit
            .Where(j => j.EntiteId == enregistrementId)
            .ToListAsync();

        var ligne = Assert.Single(lignes);
        Assert.Equal(ModulesAudit.Paiement, ligne.Module);
        Assert.Equal(ActionsAudit.Creation, ligne.Action);
        Assert.Equal(nameof(Paiement), ligne.TypeEntite);
        Assert.Equal(enregistrementId, ligne.EntiteId);
        Assert.Equal(seed.UtilisateurId, ligne.UtilisateurId);
        Assert.Equal(seed.EtablissementId, ligne.EtablissementId);
    }

    /// <summary>
    /// RAPPORT.md §83 (régression trouvée par revue indépendante, corrigée) : la première
    /// version du correctif timestamp-sync suspendait l'horodatage pour TOUTE entité touchée
    /// pendant l'application d'un changement poussé — pas seulement celle fusionnée par
    /// FusionChampsHelper. Le JournalAudit ajouté en effet de bord par
    /// AjouterAuditPaiementOuRecuPousse (même push qu'un paiement créé hors ligne) en ressortait
    /// avec HorodatagesChamps vide ("{}"), que TirerChangementsHandler transmettait ensuite tel
    /// quel à tout appareil qui tirait cette ligne — perte de données silencieuse sur le
    /// JournalAudit lui-même. Preuve contre un vrai contexte EF/Postgres que ce n'est plus le cas :
    /// la ligne journal_audit créée par ce même push porte un horodatage réel pour chacun de ses
    /// champs.
    /// </summary>
    [Fact]
    public async Task Handle_push_creation_paiement_horodate_normalement_la_ligne_journal_audit_cree_en_effet_de_bord()
    {
        var seed = await SemerDonneesFinancieresAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfJournalAuditRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var enregistrementId = Guid.NewGuid();
        var changement = CreationPaiement(enregistrementId, seed.EleveId, seed.EcheancierId, seed.ModePaiementId, 15000m, seed.UtilisateurId);
        var commande = new PousserChangementsCommand(seed.EtablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);
        Assert.Equal("Applique", resultats[0].Statut);

        await using var contexteLecture = _fixture.CreerContexte();
        var ligneAudit = await contexteLecture.JournauxAudit
            .SingleAsync(j => j.EntiteId == enregistrementId);

        var horodatages = ligneAudit.ObtenirHorodatagesChamps();
        Assert.NotEmpty(horodatages);
        Assert.True(horodatages.ContainsKey(nameof(JournalAudit.Action)));

        // Et dans la MÊME sauvegarde, le Paiement lui-même garde l'horodatage envoyé par le
        // client — pas seulement le JournalAudit créé en effet de bord à côté de lui.
        var paiement = await contexteLecture.Paiements.SingleAsync(p => p.Id == enregistrementId);
        Assert.Equal(
            changement.HorodatagesChamps[nameof(Paiement.Montant)],
            paiement.ObtenirHorodatagesChamps()[nameof(Paiement.Montant)]);
    }

    /// <summary>
    /// Contre-preuve, dans la même transaction EF/Postgres réelle : quand un
    /// 2e élément du même lot (mode 2) échoue à l'enregistrement (ici une
    /// violation de contrainte de clé étrangère sur ModePaiementId), sa
    /// ligne journal_audit — pourtant déjà ajoutée au ChangeTracker par le
    /// hook avant l'échec — ne doit PAS se retrouver en base : c'est la
    /// garantie "même unité de travail" (Task 7) que
    /// PousserChangementsHandlerTests (Application, mocks) ne peut pas
    /// observer directement faute d'état partagé simulable.
    /// </summary>
    [Fact]
    public async Task Handle_mode2_un_paiement_rejete_ne_laisse_aucune_ligne_journal_audit()
    {
        var seed = await SemerDonneesFinancieresAsync();

        await using var contexte = CreerContexteAvecIntercepteurs();
        var handler = new PousserChangementsHandler(
            new RegistreEntitesSynchronisablesEf(contexte),
            new EfChangementServeurRepository(contexte),
            new EfJournalConflitRepository(contexte),
            new EfJournalAuditRepository(contexte),
            new EfUnitOfWork(contexte),
            new SystemDateTimeProvider());

        var idOk = Guid.NewGuid();
        var idRejete = Guid.NewGuid();
        var changementOk = CreationPaiement(idOk, seed.EleveId, seed.EcheancierId, seed.ModePaiementId, 15000m, seed.UtilisateurId);
        // ModePaiementId inexistant : viole la contrainte de clé étrangère à
        // l'enregistrement, APRÈS que le hook d'audit a déjà ajouté sa ligne
        // au ChangeTracker — exactement le scénario que le test mock ne peut
        // pas prouver.
        var changementRejete = CreationPaiement(idRejete, seed.EleveId, seed.EcheancierId, Guid.NewGuid(), 15000m, seed.UtilisateurId);
        var commande = new PousserChangementsCommand(seed.EtablissementId, Guid.NewGuid(), [changementOk, changementRejete], VersionProtocole: 2, Permissions: ["paiement.creer"]);

        var resultats = await handler.Handle(commande, CancellationToken.None);

        Assert.Equal(new[] { "Applique", "Rejete" }, resultats.Select(r => r.Statut));

        await using var contexteLecture = _fixture.CreerContexte();
        Assert.Equal(1, await contexteLecture.JournauxAudit.CountAsync(j => j.EntiteId == idOk));
        Assert.Equal(0, await contexteLecture.JournauxAudit.CountAsync(j => j.EntiteId == idRejete));
        Assert.Equal(0, await contexteLecture.Set<Paiement>().CountAsync(p => p.Id == idRejete));
    }
}
