using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class IncidentDisciplinaire : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid? ClasseId { get; private set; }
    public DateTime Date { get; private set; }
    public string? Lieu { get; private set; }
    public Guid TypeIncidentId { get; private set; }
    public GraviteIncident? Gravite { get; private set; }
    public string? Description { get; private set; }
    public StatutIncident Statut { get; private set; }

    private IncidentDisciplinaire()
    {
    }

    public IncidentDisciplinaire(
        Guid etablissementId,
        Guid eleveId,
        Guid typeIncidentId,
        DateTime date,
        Guid? classeId = null,
        string? lieu = null,
        GraviteIncident? gravite = null,
        string? description = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (typeIncidentId == Guid.Empty)
            throw new DomainException("Le type d'incident est obligatoire.");
        Garde.Longueur(lieu, 200, "Le lieu");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        ClasseId = classeId;
        Date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        Lieu = lieu;
        TypeIncidentId = typeIncidentId;
        Gravite = gravite;
        Description = description;
        Statut = StatutIncident.Signale;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutIncident nouveauStatut, DateTime maintenant)
    {
        Statut = nouveauStatut;
        MarquerModifie(maintenant);
    }
}
