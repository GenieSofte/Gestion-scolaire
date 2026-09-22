using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class IncidentDisciplinaireTests
{
    [Fact]
    public void Constructeur_cree_un_incident_valide_avec_statut_signale()
    {
        var incident = new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.NotEqual(Guid.Empty, incident.Id);
        Assert.Equal(StatutIncident.Signale, incident.Statut);
        Assert.Null(incident.ClasseId);
        Assert.Null(incident.Gravite);
    }

    [Fact]
    public void Constructeur_accepte_les_champs_optionnels()
    {
        var classeId = Guid.NewGuid();
        var incident = new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow,
            classeId, "Cour de récréation", GraviteIncident.Grave, "Bagarre entre deux élèves");

        Assert.Equal(classeId, incident.ClasseId);
        Assert.Equal("Cour de récréation", incident.Lieu);
        Assert.Equal(GraviteIncident.Grave, incident.Gravite);
        Assert.Equal("Bagarre entre deux élèves", incident.Description);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new IncidentDisciplinaire(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_type_incident_vide()
    {
        Assert.Throws<DomainException>(() => new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_accepte_un_lieu_de_exactement_200_caracteres()
    {
        var lieu = new string('a', 200);
        var incident = new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, lieu: lieu);
        Assert.Equal(lieu, incident.Lieu);
    }

    [Fact]
    public void Constructeur_refuse_un_lieu_de_201_caracteres()
    {
        var lieu = new string('a', 201);
        Assert.Throws<DomainException>(() => new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, lieu: lieu));
    }

    [Fact]
    public void ChangerStatut_met_a_jour_le_statut()
    {
        var incident = new IncidentDisciplinaire(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var maintenant = DateTime.UtcNow;

        incident.ChangerStatut(StatutIncident.Traite, maintenant);

        Assert.Equal(StatutIncident.Traite, incident.Statut);
        Assert.Equal(maintenant, incident.DateModification);
    }
}
