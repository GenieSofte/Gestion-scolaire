using GenieSoft.Application.JournalAudit.Queries.ObtenirJournalAudit;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.JournalAudit;

public class ObtenirJournalAuditHandlerTests
{
    [Fact]
    public async Task Handle_resout_le_nom_complet_de_lutilisateur_de_chaque_entree()
    {
        var etablissementId = Guid.NewGuid();
        var auteur = new Utilisateur(etablissementId, "a.souley", "hash", "Aminata Souleymane");
        var horodatage = new DateTime(2026, 9, 21, 8, 0, 0, DateTimeKind.Utc);
        var entree = new Domain.Entities.JournalAudit(etablissementId, auteur.Id, "modification", horodatage, module: "notes");

        var journalAudit = new Mock<IJournalAuditRepository>();
        journalAudit.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([entree]);

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([auteur]);

        var handler = new ObtenirJournalAuditHandler(journalAudit.Object, utilisateurs.Object);

        var resultat = await handler.Handle(new ObtenirJournalAuditQuery(etablissementId), CancellationToken.None);

        var ligne = Assert.Single(resultat);
        Assert.Equal("Aminata Souleymane", ligne.NomUtilisateur);
        Assert.Equal("modification", ligne.Action);
        Assert.Equal("notes", ligne.Module);
    }

    [Fact]
    public async Task Handle_affiche_un_nom_par_defaut_si_lutilisateur_nexiste_plus()
    {
        var etablissementId = Guid.NewGuid();
        var horodatage = new DateTime(2026, 9, 21, 8, 0, 0, DateTimeKind.Utc);
        var entree = new Domain.Entities.JournalAudit(etablissementId, Guid.NewGuid(), "suppression", horodatage);

        var journalAudit = new Mock<IJournalAuditRepository>();
        journalAudit.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([entree]);

        var utilisateurs = new Mock<IUtilisateurRepository>();
        utilisateurs.Setup(r => r.ObtenirTousAsync(etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new ObtenirJournalAuditHandler(journalAudit.Object, utilisateurs.Object);

        var resultat = await handler.Handle(new ObtenirJournalAuditQuery(etablissementId), CancellationToken.None);

        Assert.Equal("Utilisateur inconnu", Assert.Single(resultat).NomUtilisateur);
    }
}
