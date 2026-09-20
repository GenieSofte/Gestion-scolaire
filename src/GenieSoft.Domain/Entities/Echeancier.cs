using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Echeancier : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }
    public decimal MontantTotal { get; private set; }
    public DateTime? Echeance { get; private set; }
    public decimal MontantPaye { get; private set; }
    public decimal Solde { get; private set; }
    public StatutEcheancier Statut { get; private set; }

    private Echeancier()
    {
    }

    public Echeancier(Guid etablissementId, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, decimal montantTotal, DateTime? echeance)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (periodeFraisId == Guid.Empty)
            throw new DomainException("La période de frais est obligatoire.");
        if (montantTotal <= 0)
            throw new DomainException("Le montant total doit être strictement positif.");
        if (montantTotal > 9_999_999_999.99m)
            throw new DomainException("Le montant total ne peut pas dépasser 9 999 999 999,99.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        MontantTotal = montantTotal;
        Echeance = echeance.HasValue ? DateTime.SpecifyKind(echeance.Value, DateTimeKind.Utc) : null;
        MontantPaye = 0m;
        Solde = montantTotal;
        Statut = StatutEcheancier.Actif;
        DateCreation = DateTime.UtcNow;
    }

    public void AppliquerPaiement(decimal montant, DateTime maintenant)
    {
        if (montant <= 0)
            throw new DomainException("Le montant du paiement doit être strictement positif.");
        if (montant > Solde)
            throw new DomainException("Le montant du paiement dépasse le solde restant de l'échéancier.");

        MontantPaye += montant;
        Solde -= montant;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }

    public void RetirerPaiement(decimal montant, DateTime maintenant)
    {
        if (montant <= 0)
            throw new DomainException("Le montant à retirer doit être strictement positif.");

        MontantPaye -= montant;
        if (MontantPaye < 0m)
            MontantPaye = 0m;
        Solde = MontantTotal - MontantPaye;
        Statut = Solde <= 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }
}
