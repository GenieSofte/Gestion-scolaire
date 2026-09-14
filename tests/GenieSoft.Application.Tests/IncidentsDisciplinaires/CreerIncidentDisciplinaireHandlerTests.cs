using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.IncidentsDisciplinaires.Commands.CreerIncidentDisciplinaire;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;

namespace GenieSoft.Application.Tests.IncidentsDisciplinaires;

public class CreerIncidentDisciplinaireHandlerTests
{
    private static CreerIncidentDisciplinaireHandler CreerHandler(
        Guid etablissementId, out Mock<IIncidentDisciplinaireRepository> incidents, out Mock<IEleveRepository> eleves,
        out Mock<IClasseRepository> classes, out Mock<ITypeIncidentRepository> typesIncident, out Mock<IUnitOfWork> uow,
        bool eleveTrouve = true, bool classeTrouve = true, TypeIncident? typeRetourne = null, bool typeIntrouvable = false)
    {
        incidents = new Mock<IIncidentDisciplinaireRepository>();
        eleves = new Mock<IEleveRepository>();
        eleves.Setup(e => e.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(eleveTrouve ? new Eleve(etablissementId, "M001", "Aïcha", "Moussa", DateTime.UtcNow.AddYears(-12), Guid.NewGuid()) : null);
        classes = new Mock<IClasseRepository>();
        classes.Setup(c => c.ObtenirParIdAsync(It.IsAny<Guid>(), etablissementId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(classeTrouve ? new Classe(etablissementId, "6e A", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General) : null);
        typesIncident = new Mock<ITypeIncidentRepository>();
        typesIncident.Setup(t => t.ObtenirParIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(typeIntrouvable ? null : (typeRetourne ?? new TypeIncident("BAGARRE", "Bagarre", true, null)));
        uow = new Mock<IUnitOfWork>();

        return new CreerIncidentDisciplinaireHandler(incidents.Object, eleves.Object, classes.Object, typesIncident.Object, uow.Object);
    }

    [Fact]
    public async Task Handle_cree_un_incident_sans_classe_et_retourne_son_identifiant()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out var incidents, out _, out _, out _, out var uow);
        var commande = new CreerIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, null, null, null, null);

        var id = await handler.Handle(commande, CancellationToken.None);

        Assert.NotEqual(Guid.Empty, id);
        incidents.Verify(i => i.Ajouter(It.IsAny<IncidentDisciplinaire>()), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_refuse_si_eleve_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, eleveTrouve: false);
        var commande = new CreerIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, null, null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_classe_fournie_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, classeTrouve: false);
        var commande = new CreerIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_type_incident_introuvable()
    {
        var etablissementId = Guid.NewGuid();
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, typeIntrouvable: true);
        var commande = new CreerIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, null, null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_refuse_si_type_incident_appartient_a_un_autre_etablissement()
    {
        var etablissementId = Guid.NewGuid();
        var typeDunAutreEtablissement = new TypeIncident("BAGARRE", "Bagarre", systeme: false, etablissementId: Guid.NewGuid());
        var handler = CreerHandler(etablissementId, out _, out _, out _, out _, out _, typeRetourne: typeDunAutreEtablissement);
        var commande = new CreerIncidentDisciplinaireCommand(etablissementId, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, null, null, null, null);

        await Assert.ThrowsAsync<RessourceReferenceeIntrouvableException>(() => handler.Handle(commande, CancellationToken.None));
    }
}
