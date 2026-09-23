using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Sanction : EntiteEtablissement
{
    public Guid IncidentId { get; private set; }
    public Guid EleveId { get; private set; }
    public Guid TypeSanctionId { get; private set; }
    public DateTime? DateDebut { get; private set; }
    public DateTime? DateFin { get; private set; }
    public StatutSanction Statut { get; private set; }
    public string? MotifAnnulation { get; private set; }
    public Guid? DecidePar { get; private set; }
    public Guid? ValidePar { get; private set; }

    private Sanction()
    {
    }

    public Sanction(
        Guid etablissementId,
        Guid incidentId,
        Guid eleveId,
        Guid typeSanctionId,
        DateTime? dateDebut = null,
        DateTime? dateFin = null,
        Guid? decidePar = null)
    {
        if (incidentId == Guid.Empty)
            throw new DomainException("L'incident disciplinaire est obligatoire.");
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (typeSanctionId == Guid.Empty)
            throw new DomainException("Le type de sanction est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        IncidentId = incidentId;
        EleveId = eleveId;
        TypeSanctionId = typeSanctionId;
        DateDebut = dateDebut.HasValue ? DateTime.SpecifyKind(dateDebut.Value, DateTimeKind.Utc) : null;
        DateFin = dateFin.HasValue ? DateTime.SpecifyKind(dateFin.Value, DateTimeKind.Utc) : null;
        Statut = StatutSanction.Proposee;
        DecidePar = decidePar;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutSanction nouveauStatut, DateTime maintenant, Guid? validePar = null, string? motifAnnulation = null)
    {
        Garde.Longueur(motifAnnulation, 500, "Le motif d'annulation");

        Statut = nouveauStatut;

        if (nouveauStatut == StatutSanction.Validee)
            ValidePar = validePar;

        if (nouveauStatut == StatutSanction.Annulee)
            MotifAnnulation = motifAnnulation;

        MarquerModifie(maintenant);
    }
}
