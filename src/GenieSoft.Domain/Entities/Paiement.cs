using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Paiement : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid EcheancierId { get; private set; }
    public decimal Montant { get; private set; }
    public DateTime DatePaiement { get; private set; }
    public Guid ModePaiementId { get; private set; }
    public string? ReferenceTransaction { get; private set; }
    public Guid? RecuId { get; private set; }
    public Guid? EnregistrePar { get; private set; }

    private Paiement()
    {
    }

    public Paiement(Guid etablissementId, Guid eleveId, Guid echeancierId, decimal montant, DateTime datePaiement, Guid modePaiementId, string? referenceTransaction, Guid? enregistrePar)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (echeancierId == Guid.Empty)
            throw new DomainException("L'échéancier est obligatoire.");
        if (modePaiementId == Guid.Empty)
            throw new DomainException("Le mode de paiement est obligatoire.");
        if (montant <= 0)
            throw new DomainException("Le montant du paiement doit être strictement positif.");
        if (montant > 9_999_999_999.99m)
            throw new DomainException("Le montant du paiement ne peut pas dépasser 9 999 999 999,99.");
        if (referenceTransaction is { Length: > 100 })
            throw new DomainException("La référence de transaction ne peut pas dépasser 100 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        EcheancierId = echeancierId;
        Montant = montant;
        DatePaiement = DateTime.SpecifyKind(datePaiement, DateTimeKind.Utc);
        ModePaiementId = modePaiementId;
        ReferenceTransaction = referenceTransaction;
        EnregistrePar = enregistrePar;
        DateCreation = DateTime.UtcNow;
    }

    public void LierRecu(Guid recuId, DateTime maintenant)
    {
        RecuId = recuId;
        MarquerModifie(maintenant);
    }
}
