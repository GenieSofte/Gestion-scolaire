using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Une année déjà connue du serveur ne naît pas une 2e fois par la synchronisation ; la même année créée sur deux postes se fusionne.</summary>
public class PousserChangementsAnneeDoublonTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly DateTime Debut = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private static async Task<(ResultatChangementDto Resultat, Mock<IRegistreEntitesSynchronisables> Registre)> Pousser(
        IReadOnlyList<AnneeScolaire> serveur, Guid id, string libelle, params string[] permissions)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        foreach (var a in serveur)
            registre.Setup(r => r.ObtenirParIdAsync("anneescolaire", a.Id, It.IsAny<CancellationToken>())).ReturnsAsync(a);
        var annees = new Mock<IAnneeScolaireRepository>();
        annees.Setup(r => r.ObtenirToutesAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(serveur);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            anneesScolaires: annees.Object);

        var valeurs = new Dictionary<string, object?>
        {
            [nameof(AnneeScolaire.EtablissementId)] = EtablissementId,
            [nameof(AnneeScolaire.Libelle)] = libelle,
            [nameof(AnneeScolaire.DateDebut)] = Debut,
            [nameof(AnneeScolaire.DateFin)] = Fin,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "anneescolaire", id, "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
        var resultat = Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2), CancellationToken.None));
        return (resultat, registre);
    }

    [Fact]
    public async Task Une_annee_du_meme_nom_qu_une_annee_du_serveur_est_refusee_avec_un_message_clair()
    {
        var existante = new AnneeScolaire(EtablissementId, "2026-2027", Debut, Fin); // ancienne ligne, identifiant aléatoire

        var (resultat, registre) = await Pousser([existante], Guid.NewGuid(), "2026-2027", "annee_scolaire.creer");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("L'année 2026-2027 existe déjà sur le serveur : ce changement n'a pas été envoyé. Rien n'est effacé sur ce poste.", resultat.Motif);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task La_meme_annee_creee_sur_deux_postes_se_fusionne_au_lieu_de_se_dedoubler()
    {
        var id = AnneeScolaire.IdentifiantPour(EtablissementId, Debut, Fin);
        var premiere = new AnneeScolaire(EtablissementId, "2026-2027", Debut, Fin, id);

        var (resultat, registre) = await Pousser([premiere], id, "2026 - 2027", "annee_scolaire.creer", "annee_scolaire.modifier");

        Assert.NotEqual("Rejete", resultat.Statut);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }
}
