using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Carte scolaire poussée par un poste (RAPPORT.md §127.6-D, lot 2) : le serveur revalide le droit, l'unicité de la carte valable
/// d'un élève pour l'année (deux postes hors ligne) et le sens unique des statuts.</summary>
public class PousserChangementsCarteScolaireTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid AnneeId = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);

    private sealed class Contexte
    {
        public Mock<IRegistreEntitesSynchronisables> Registre { get; } = new();
        public Mock<IUnitOfWork> Uow { get; } = new();
        public Mock<ICartesScolairesRepository> Cartes { get; } = new();
        public PousserChangementsHandler Handler { get; }

        public Contexte()
        {
            Uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
            var horloge = new Mock<IDateTimeProvider>();
            horloge.Setup(h => h.Maintenant).Returns(Maintenant);
            Registre.Setup(r => r.ObtenirParIdAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((EntiteBase?)null);
            Handler = new PousserChangementsHandler(
                Registre.Object, new Mock<IChangementServeurRepository>().Object, new Mock<IJournalConflitRepository>().Object,
                new Mock<IJournalAuditRepository>().Object, Uow.Object, horloge.Object, cartesScolaires: Cartes.Object);
        }
    }

    private static JsonElement Json(object? valeur) => JsonSerializer.SerializeToElement(valeur);

    private static ChangementEntrantDto Creation(Guid id, string numero = "CSB-0142 · 26 · 1")
    {
        var champs = new Dictionary<string, JsonElement>
        {
            [nameof(CarteScolaire.EleveId)] = Json(EleveId),
            [nameof(CarteScolaire.InscriptionId)] = Json(Guid.NewGuid()),
            [nameof(CarteScolaire.AnneeScolaireId)] = Json(AnneeId),
            [nameof(CarteScolaire.Rang)] = Json(1),
            [nameof(CarteScolaire.Numero)] = Json(numero),
            [nameof(CarteScolaire.Statut)] = Json(StatutCarteScolaire.Valable),
            [nameof(CarteScolaire.EmiseLe)] = Json(Maintenant),
        };
        return new ChangementEntrantDto(Guid.NewGuid(), "cartescolaire", id, "Creation", champs,
            champs.Keys.ToDictionary(k => k, _ => Maintenant));
    }

    private static PousserChangementsCommand Commande(ChangementEntrantDto changement, params string[] permissions) =>
        new(EtablissementId, Guid.NewGuid(), [changement], VersionProtocole: 2, Permissions: permissions);

    [Fact]
    public async Task Une_premiere_carte_valable_est_appliquee()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid()), "carte_scolaire.emettre"), CancellationToken.None);

        Assert.Equal("Applique", resultats[0].Statut);
        c.Registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(e => e is CarteScolaire)), Times.Once);
    }

    [Fact]
    public async Task Un_numero_de_carte_deja_utilise_est_refuse_avec_un_motif_clair()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Cartes.Setup(r => r.ExisteNumeroAsync(EtablissementId, "CSB-0142 · 26 · 1", id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var resultats = await c.Handler.Handle(Commande(Creation(id), "carte_scolaire.emettre"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("Le numéro de carte CSB-0142 · 26 · 1 est déjà utilisé par une autre carte : établissez de nouveau la carte de cet élève.", resultats[0].Motif);
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Une_seconde_carte_valable_emise_sur_un_autre_poste_est_refusee_avec_un_motif_clair()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        c.Cartes.Setup(r => r.ExisteAutreCarteValableAsync(EtablissementId, EleveId, AnneeId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultats = await c.Handler.Handle(Commande(Creation(id), "carte_scolaire.emettre"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal(
            "L'élève a déjà une carte valable pour cette année : la carte n° CSB-0142 · 26 · 1 est refusée. Remplacez la carte existante si une nouvelle carte est nécessaire.",
            resultats[0].Motif);
    }

    [Fact]
    public async Task Sans_le_droit_d_etablir_une_carte_la_creation_est_refusee()
    {
        var c = new Contexte();

        var resultats = await c.Handler.Handle(Commande(Creation(Guid.NewGuid()), "eleve.consulter"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Une_carte_remplacee_ne_redevient_pas_valable()
    {
        var c = new Contexte();
        var carte = CarteScolaire.Emettre(EtablissementId, EleveId, Guid.NewGuid(), AnneeId, "CSB-0142", 2026, 1, null, Maintenant);
        carte.Remplacer("Abîmée", Maintenant);
        c.Registre.Setup(r => r.ObtenirParIdAsync("cartescolaire", carte.Id, It.IsAny<CancellationToken>())).ReturnsAsync(carte);
        var champs = new Dictionary<string, JsonElement> { [nameof(CarteScolaire.Statut)] = Json(StatutCarteScolaire.Valable) };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "cartescolaire", carte.Id, "Modification", champs,
            new Dictionary<string, DateTime> { [nameof(CarteScolaire.Statut)] = Maintenant.AddMinutes(5) });

        var resultats = await c.Handler.Handle(Commande(changement, "carte_scolaire.remplacer"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("La carte n° CSB-0142-26-1 n'est plus valable : elle ne peut plus changer de statut.", resultats[0].Motif);
    }

    [Fact]
    public async Task Un_code_court_deja_porte_par_une_autre_carte_est_refuse()
    {
        var c = new Contexte();
        var id = Guid.NewGuid();
        var creation = Creation(id);
        var champs = new Dictionary<string, JsonElement>(creation.Champs) { [nameof(CarteScolaire.Code)] = Json("K7M2QX9P") };
        var horodatages = new Dictionary<string, DateTime>(creation.HorodatagesChamps) { [nameof(CarteScolaire.Code)] = Maintenant };
        c.Cartes.Setup(r => r.ExisteCodeAsync(EtablissementId, "K7M2QX9P", id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var resultats = await c.Handler.Handle(
            Commande(creation with { Champs = champs, HorodatagesChamps = horodatages }, "carte_scolaire.emettre"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("Le code K7M2QX9P est déjà porté par une autre carte : établissez de nouveau la carte de cet élève.", resultats[0].Motif);
        c.Registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Le_code_d_une_carte_ne_change_jamais()
    {
        var c = new Contexte();
        var carte = CarteScolaire.Emettre(EtablissementId, EleveId, Guid.NewGuid(), AnneeId, "CSB-0142", 2026, 1, null, Maintenant, "K7M2QX9P");
        c.Registre.Setup(r => r.ObtenirParIdAsync("cartescolaire", carte.Id, It.IsAny<CancellationToken>())).ReturnsAsync(carte);
        var champs = new Dictionary<string, JsonElement> { [nameof(CarteScolaire.Code)] = Json("P4WX7HKD") };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "cartescolaire", carte.Id, "Modification", champs,
            new Dictionary<string, DateTime> { [nameof(CarteScolaire.Code)] = Maintenant.AddMinutes(5) });

        var resultats = await c.Handler.Handle(Commande(changement, "carte_scolaire.remplacer", "carte_scolaire.emettre"), CancellationToken.None);

        Assert.Equal("Rejete", resultats[0].Statut);
        Assert.Equal("Le code de la carte n° CSB-0142-26-1 ne peut pas changer : il est imprimé sur la carte.", resultats[0].Motif);
    }

    [Fact]
    public async Task Un_poste_ne_peut_pas_changer_le_code_de_l_ecole()
    {
        var c = new Contexte();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        typeof(EntiteBase).GetProperty(nameof(EntiteBase.Id))!.SetValue(etablissement, EtablissementId); // l'école du poste qui pousse
        etablissement.AttribuerCodeEcoleCarte("B7Q4", Maintenant);
        c.Registre.Setup(r => r.ObtenirParIdAsync("etablissement", EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var champs = new Dictionary<string, JsonElement> { [nameof(Etablissement.CodeEcoleCarte)] = Json("ZZZZ") };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "etablissement", EtablissementId, "Modification", champs,
            new Dictionary<string, DateTime> { [nameof(Etablissement.CodeEcoleCarte)] = Maintenant.AddMinutes(5) });

        await c.Handler.Handle(Commande(changement, "etablissement.modifier"), CancellationToken.None);

        Assert.Equal("B7Q4", etablissement.CodeEcoleCarte);
    }

    [Fact]
    public async Task Remplacer_une_carte_exige_le_droit_de_remplacement()
    {
        var c = new Contexte();
        var carte = CarteScolaire.Emettre(EtablissementId, EleveId, Guid.NewGuid(), AnneeId, "CSB-0142", 2026, 1, null, Maintenant);
        c.Registre.Setup(r => r.ObtenirParIdAsync("cartescolaire", carte.Id, It.IsAny<CancellationToken>())).ReturnsAsync(carte);
        var champs = new Dictionary<string, JsonElement> { [nameof(CarteScolaire.Statut)] = Json(StatutCarteScolaire.Remplacee) };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "cartescolaire", carte.Id, "Modification", champs,
            new Dictionary<string, DateTime> { [nameof(CarteScolaire.Statut)] = Maintenant.AddMinutes(5) });

        var refuse = await c.Handler.Handle(Commande(changement, "carte_scolaire.emettre"), CancellationToken.None);
        var accepte = await c.Handler.Handle(Commande(changement with { IdChangementClient = Guid.NewGuid() }, "carte_scolaire.remplacer"),
            CancellationToken.None);

        Assert.Equal("Rejete", refuse[0].Statut);
        Assert.Equal("Fusionne", accepte[0].Statut);
        Assert.Equal(StatutCarteScolaire.Remplacee, carte.Statut);
    }
}
