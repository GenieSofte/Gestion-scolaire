using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Sanctions.Commands.CreerSanction;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.Sanctions;

public class CreerSanctionHandlerTests
{
    private static CreerSanctionHandler CreerHandler(
        Guid etablissementId, out Mock<ISanctionRepository> sanctions, out Mock<IIncidentDisciplinaireRepository> incidents,
        out Mock<IEleveRepository> eleves, out Mock<ITypeSanctionRepository> typesSanction, out Mock<IUnitOfWork> uow,
        out Guid eleveIdIncident,
        bool incidentTrouve = true, bool eleveTrouve = true, TypeSanction? typeRetourne = null, bool typeIntrouvable = false)
    {
        eleveIdIncident = Guid.NewGuid();
        sanctions = new Mock<ISanctionRepository>();
        incidents = new Mock<IIncidentDisciplinaireRepository>();
        incidents.Setup(i => i.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(incidentTrouve ? new IncidentDisciplinaire(etablissementId, eleveIdIncident, Guid.NewGuid(), DateTime.UtcNow) : null);
        eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-12), Guid.NewGuid()) : null);
        typesSanction = new Mock<ITypeSanctionRepository>();
        typesSanction.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(typeIntrouvable ? null : (typeRetourne ?? new TypeSanction("AVERTISSEMENT", "Avertissement", true, null)));
        uow = new Mock<IUnitOfWork>();

        return new CreerSanctionHandler(sanctions.Object, incidents.Object, eleves.Object, typesSanction.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_une_sanction_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out var sanctions, out _, out _, out _, out var uow, out var eleveIdIncident);
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), eleveIdIncident, Guid.NewGuid(), null, null, Guid.NewGuid());

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        sanctions.Verify(s => s.Ajouter(It.IsAny<Sanction>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_incident_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, out _, incidentTrouve: false);
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, out _, eleveTrouve: false);
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_type_sanction_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, out var eleveIdIncident, typeIntrouvable: true);
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), eleveIdIncident, Guid.NewGuid(), null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_type_sanction_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var typeDunAutreEtablissement = new TypeSanction("AVERTISSEMENT", "Avertissement", systeme: false, etablissementId: Guid.NewGuid());
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, out var eleveIdIncident, typeRetourne: typeDunAutreEtablissement);
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), eleveIdIncident, Guid.NewGuid(), null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_de_la_sanction_differe_de_eleve_de_incident()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, out var eleveIdIncident);
        // EleveId de la commande volontairement différent de eleveIdIncident (l'élève de l'incident lié).
        var commande = new CreerSanctionCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null);

        Assert.NotEqual(eleveIdIncident, commande.EleveId);
        await Assert.ThrowsAsync<ErreurValidationException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
