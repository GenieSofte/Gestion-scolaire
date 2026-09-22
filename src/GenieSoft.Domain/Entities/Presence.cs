using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Presence : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid ClasseId { get; private set; }
    public DateTime Date { get; private set; }
    public StatutPresence Statut { get; private set; }
    public Guid? MotifAbsenceId { get; private set; }
    public StatutJustification? JustificationStatut { get; private set; }
    public Guid? EnregistrePar { get; private set; }

    private Presence()
    {
    }

    public Presence(
        Guid etablissementId,
        Guid eleveId,
        Guid classeId,
        DateTime date,
        StatutPresence statut,
        Guid? motifAbsenceId = null,
        StatutJustification? justificationStatut = null,
        Guid? enregistrePar = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        ClasseId = classeId;
        Date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        Statut = statut;
        MotifAbsenceId = motifAbsenceId;
        JustificationStatut = justificationStatut;
        EnregistrePar = enregistrePar;
        DateCreation = DateTime.UtcNow;
    }

    public void Justifier(StatutJustification nouveauStatut, DateTime maintenant)
    {
        JustificationStatut = nouveauStatut;
        MarquerModifie(maintenant);
    }

    public void Modifier(StatutPresence nouveauStatut, Guid? motifAbsenceId, DateTime maintenant)
    {
        Statut = nouveauStatut;
        MotifAbsenceId = motifAbsenceId;
        MarquerModifie(maintenant);
    }
}
