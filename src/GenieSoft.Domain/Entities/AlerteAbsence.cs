using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class AlerteAbsence : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public TypeAlerte TypeAlerte { get; private set; }
    public int? SeuilAtteint { get; private set; }
    public string? Message { get; private set; }
    public StatutAlerte Statut { get; private set; }

    private AlerteAbsence()
    {
    }

    public AlerteAbsence(Guid etablissementId, Guid eleveId, TypeAlerte typeAlerte, int? seuilAtteint = null, string? message = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        Garde.Longueur(message, 500, "Le message");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeAlerte = typeAlerte;
        SeuilAtteint = seuilAtteint;
        Message = message;
        Statut = StatutAlerte.Active;
        DateCreation = DateTime.UtcNow;
    }

    public void ChangerStatut(StatutAlerte nouveauStatut, DateTime maintenant)
    {
        Statut = nouveauStatut;
        MarquerModifie(maintenant);
    }
}
