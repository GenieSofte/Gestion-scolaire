using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class GrilleTarifaire : EntiteEtablissement
{
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }
    public Secteur Secteur { get; private set; }
    public TypeEnseignement TypeEnseignement { get; private set; }
    public decimal Montant { get; private set; }

    private GrilleTarifaire()
    {
    }

    public GrilleTarifaire(Guid etablissementId, Guid typeFraisId, Guid periodeFraisId, Secteur secteur, TypeEnseignement typeEnseignement, decimal montant)
    {
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (periodeFraisId == Guid.Empty)
            throw new DomainException("La période de frais est obligatoire.");
        if (montant <= 0)
            throw new DomainException("Le montant doit être strictement positif.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        Secteur = secteur;
        TypeEnseignement = typeEnseignement;
        Montant = montant;
        DateCreation = DateTime.UtcNow;
    }
}
