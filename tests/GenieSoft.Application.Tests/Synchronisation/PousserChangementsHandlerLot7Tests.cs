using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Point 3.2, lot 7 (RAPPORT.md §125) : la revalidation serveur du push générique s'étend aux tables dont le service local gardait déjà
/// son chemin côté client. Chaque table n'accepte que les permissions de ses services locaux — y compris les effets en cascade d'un autre service
/// (archiver une année scolaire archive ses périodes, archiver un type de frais archive ses tarifs, choisir un modèle de bulletin écrit sur le
/// niveau) — et une table sans chemin client gardé (élève, enseignant à la création) n'est jamais refusée.</summary>
public class PousserChangementsHandlerLot7Tests
{
    private static readonly string[] SansPermissionMetier = ["synchronisation.pousser"];

    private static async Task<IReadOnlyList<ResultatChangementDto>> PousserAsync(
        string table, string operation, string[] permissions, EntiteBase? existante = null, Mock<IRegistreEntitesSynchronisables>? registre = null)
    {
        var enregistrementId = existante?.Id ?? Guid.NewGuid();
        registre ??= new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync(table, enregistrementId, It.IsAny<CancellationToken>())).ReturnsAsync(existante);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);

        var changement = new ChangementEntrantDto(
            Guid.NewGuid(), table, enregistrementId, operation, new Dictionary<string, JsonElement>(), new Dictionary<string, DateTime>());
        var handler = new PousserChangementsHandler(
            registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
            new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object);

        return await handler.Handle(
            new PousserChangementsCommand((existante is null ? null : EntiteEtablissementHelper.ObtenirEtablissementId(existante)) ?? Guid.NewGuid(), Guid.NewGuid(), [changement], Permissions: permissions),
            CancellationToken.None);
    }

    // =====================================================================================================
    // Créations : une seule permission possible par table
    // =====================================================================================================

    public static TheoryData<string, string> CreationsParTable => new()
    {
        { "anneescolaire", "annee_scolaire.creer" },
        { "periodenotation", "periode_notation.creer" },
        { "filiere", "filiere.creer" },
        { "niveauclasse", "niveau_classe.creer" },
        { "typeevaluation", "type_evaluation.creer" },
        { "statuteleve", "statut_eleve.creer" },
        { "statutenseignant", "statut_enseignant.creer" },
        { "typefiliere", "type_filiere.creer" },
        { "typefrais", "type_frais.creer" },
        { "periodefrais", "periode_frais.creer" },
        { "grilletarifaire", "grille_tarifaire.creer" },
        { "tuteur", "tuteur.creer" },
        { "elevetuteur", "eleve_tuteur.creer" },
        { "etablissementcycleactif", "etablissement_cycle.creer" },
        { "etablissementtypeenseignementactif", "etablissement_type_enseignement.creer" },
        { "note", "note.creer" },
        { "evaluation", "evaluation.creer" },
        { "decisionconseilclasse", "bulletin.generer" },
        { "appreciationmatiere", "note.creer" },
        { "gabaritbulletin", "gabarit_bulletin.creer" },
    };

    [Theory]
    [MemberData(nameof(CreationsParTable))]
    public async Task Une_creation_sans_la_permission_metier_est_refusee(string table, string permission)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => PousserAsync(table, "Creation", SansPermissionMetier, registre: registre));

        Assert.Contains($"({table})", erreur.Message);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
        Assert.NotEmpty(permission);
    }

    [Theory]
    [MemberData(nameof(CreationsParTable))]
    public async Task Une_creation_avec_la_permission_metier_est_acceptee(string table, string permission)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();

        var resultats = await PousserAsync(table, "Creation", [permission], registre: registre);

        Assert.Equal("Applique", resultats[0].Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Once);
    }

    [Fact]
    public async Task La_permission_d_une_autre_table_ne_suffit_pas()
    {
        // Avoir le droit de créer un type de frais ne donne pas celui de créer une période de frais.
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("periodefrais", "Creation", ["type_frais.creer"]));
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("note", "Creation", ["note.modifier"]));
    }

    [Fact]
    public async Task Sans_aucune_permission_transmise_la_creation_est_refusee()
    {
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("filiere", "Creation", []));
    }

    // =====================================================================================================
    // Modifications : tous les chemins locaux, cascades comprises
    // =====================================================================================================

    public static TheoryData<string> TablesModifiables => new()
    {
        "anneescolaire", "periodenotation", "filiere", "niveauclasse", "typeevaluation", "typefrais", "periodefrais", "grilletarifaire",
        "eleve", "enseignant", "note", "evaluation", "decisionconseilclasse", "appreciationmatiere", "gabaritbulletin",
    };

    [Theory]
    [MemberData(nameof(TablesModifiables))]
    public async Task Une_modification_sans_la_permission_metier_est_refusee(string table)
    {
        var erreur = await Assert.ThrowsAsync<DomainException>(() => PousserAsync(table, "Modification", SansPermissionMetier));

        Assert.Contains($"({table})", erreur.Message);
    }

    [Fact]
    public async Task Une_modification_d_annee_scolaire_accepte_modifier_ou_archiver_pas_creer()
    {
        var annee = new AnneeScolaire(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));

        Assert.Equal("Fusionne", (await PousserAsync("anneescolaire", "Modification", ["annee_scolaire.modifier"], annee))[0].Statut);
        Assert.Equal("Fusionne", (await PousserAsync("anneescolaire", "Modification", ["annee_scolaire.archiver"], annee))[0].Statut);
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("anneescolaire", "Modification", ["annee_scolaire.creer"], annee));
    }

    /// <summary>Archiver une année scolaire archive aussi ses périodes de notation (ServiceAnneesScolairesLocal) : la permission d'archiver
    /// l'année doit suffire à pousser ces périodes, sinon l'archivage d'une année serait rejeté à moitié.</summary>
    [Fact]
    public async Task Archiver_une_annee_pousse_aussi_ses_periodes_avec_la_meme_permission()
    {
        var periode = new PeriodeNotation(Guid.NewGuid(), Guid.NewGuid(), "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 1));

        var resultats = await PousserAsync("periodenotation", "Modification", ["annee_scolaire.archiver"], periode);

        Assert.Equal("Fusionne", resultats[0].Statut);
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("periodenotation", "Modification", ["annee_scolaire.modifier"], periode));
    }

    /// <summary>« Choisir le modèle de bulletin d'un niveau » (ServiceModelesBulletinLocal) écrit sur le niveau de classe sous la permission
    /// gabarit_bulletin.creer : elle doit suffire, comme niveau_classe.modifier.</summary>
    [Fact]
    public async Task Choisir_le_modele_d_un_niveau_pousse_le_niveau_avec_la_permission_des_modeles()
    {
        var niveau = new NiveauClasse(Guid.NewGuid(), "6ème", Cycle.College);

        Assert.Equal("Fusionne", (await PousserAsync("niveauclasse", "Modification", ["gabarit_bulletin.creer"], niveau))[0].Statut);
        Assert.Equal("Fusionne", (await PousserAsync("niveauclasse", "Modification", ["niveau_classe.modifier"], niveau))[0].Statut);
        Assert.Equal("Fusionne", (await PousserAsync("niveauclasse", "Modification", ["niveau_classe.archiver"], niveau))[0].Statut);
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("niveauclasse", "Modification", ["niveau_classe.creer"], niveau));
    }

    /// <summary>Un élève se modifie par « modifier » ou par « changer le statut » (archiver, réactiver) ; il se crée avec « eleve.creer », le
    /// droit de la route du serveur (synchronisation fermée par défaut, 2026-10-28 : la création était jusque-là ouverte à tout compte).</summary>
    [Fact]
    public async Task Un_eleve_se_modifie_avec_modifier_ou_changer_le_statut_et_se_cree_avec_eleve_creer()
    {
        var eleve = new Eleve(Guid.NewGuid(), "NE-0001", "Aminata", "Souleymane", new DateTime(2012, 3, 15), Guid.NewGuid());

        Assert.Equal("Fusionne", (await PousserAsync("eleve", "Modification", ["eleve.modifier"], eleve))[0].Statut);
        Assert.Equal("Fusionne", (await PousserAsync("eleve", "Modification", ["eleve.changer_statut"], eleve))[0].Statut);
        Assert.Equal("Applique", (await PousserAsync("eleve", "Creation", ["eleve.creer"]))[0].Statut);
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("eleve", "Creation", SansPermissionMetier));
    }

    [Fact]
    public async Task Un_enseignant_se_cree_avec_enseignant_creer_et_se_modifie_avec_une_permission()
    {
        Assert.Equal("Applique", (await PousserAsync("enseignant", "Creation", ["enseignant.creer"]))[0].Statut);
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("enseignant", "Creation", SansPermissionMetier));
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("enseignant", "Modification", SansPermissionMetier));
    }

    /// <summary>Une note se modifie directement (note.modifier), par la saisie d'une classe entière (note.creer met à jour une note existante) et par
    /// la neutralisation, réservée à la direction une fois l'évaluation verrouillée (evaluation.valider).</summary>
    [Fact]
    public async Task Une_note_se_modifie_par_les_trois_chemins_locaux()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 12m);

        foreach (var permission in new[] { "note.modifier", "note.creer", "evaluation.valider" })
        {
            Assert.Equal("Fusionne", (await PousserAsync("note", "Modification", [permission], note))[0].Statut);
        }

        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("note", "Modification", ["evaluation.creer"], note));
    }

    [Fact]
    public async Task Une_evaluation_ne_se_modifie_ni_avec_la_permission_de_creation_ni_avec_celle_d_une_note()
    {
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("evaluation", "Modification", ["evaluation.creer"]));
        await Assert.ThrowsAsync<DomainException>(() => PousserAsync("evaluation", "Modification", ["note.modifier"]));
    }

    // =====================================================================================================
    // Archiver un type ou une période de frais archive aussi ses tarifs
    // =====================================================================================================

    [Fact]
    public async Task Les_tarifs_se_poussent_avec_leur_permission_ou_celle_du_type_ou_de_la_periode_archives()
    {
        foreach (var permission in new[] { "grille_tarifaire.modifier", "grille_tarifaire.archiver", "type_frais.archiver", "periode_frais.archiver" })
        {
            // Aucune ligne n'existe côté serveur : le handler rejette la modification d'une ligne absente, mais pas pour une raison de permission.
            var erreur = await Record.ExceptionAsync(() => PousserAsync("grilletarifaire", "Modification", [permission]));
            Assert.DoesNotContain("permission nécessaire", erreur?.Message ?? string.Empty);
        }

        var refus = await Assert.ThrowsAsync<DomainException>(() => PousserAsync("grilletarifaire", "Modification", ["grille_tarifaire.creer"]));
        Assert.Contains("permission nécessaire", refus.Message);
    }

    [Fact]
    public async Task Renommer_un_type_ou_une_periode_de_frais_exige_la_permission_de_creation_archiver_celle_d_archivage()
    {
        foreach (var table in new[] { "typefrais", "periodefrais" })
        {
            var prefixe = table == "typefrais" ? "type_frais" : "periode_frais";
            foreach (var permission in new[] { $"{prefixe}.creer", $"{prefixe}.archiver" })
            {
                var erreur = await Record.ExceptionAsync(() => PousserAsync(table, "Modification", [permission]));
                Assert.DoesNotContain("permission nécessaire", erreur?.Message ?? string.Empty);
            }

            await Assert.ThrowsAsync<DomainException>(() => PousserAsync(table, "Modification", [$"{prefixe}.consulter"]));
        }
    }

    // =====================================================================================================
    // Ce qui n'a pas de chemin local gardé, ou aucune modification possible, n'est pas refusé à tort
    // =====================================================================================================

    [Theory]
    [InlineData("statuteleve")]
    [InlineData("statutenseignant")]
    [InlineData("typefiliere")]
    [InlineData("tuteur")]
    [InlineData("elevetuteur")]
    [InlineData("etablissementcycleactif")]
    [InlineData("etablissementtypeenseignementactif")]
    public async Task Une_table_sans_aucune_modification_locale_n_est_pas_revalidee_en_modification(string table)
    {
        // Aucun service local ne modifie ces lignes après création : exiger une permission ici bloquerait un chemin qui n'existe pas.
        var erreur = await Record.ExceptionAsync(() => PousserAsync(table, "Modification", SansPermissionMetier));

        Assert.DoesNotContain("permission nécessaire", erreur?.Message ?? string.Empty);
    }
}
