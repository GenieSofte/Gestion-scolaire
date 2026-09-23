using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Recu : EntiteEtablissement
{
    public string NumeroRecu { get; private set; } = null!;
    public Guid EleveId { get; private set; }
    public Guid? PaiementId { get; private set; }
    public decimal Montant { get; private set; }
    public string? Motif { get; private set; }
    public DateTime DateEmission { get; private set; }
    public Guid? EmisPar { get; private set; }
    public bool Annule { get; private set; }
    public string? MotifAnnulation { get; private set; }

    private Recu()
    {
    }

    public Recu(Guid etablissementId, string numeroRecu, Guid eleveId, Guid? paiementId, decimal montant, string? motif, DateTime dateEmission, Guid? emisPar)
    {
        if (string.IsNullOrWhiteSpace(numeroRecu))
            throw new DomainException("Le numéro de reçu est obligatoire.");
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (montant <= 0)
            throw new DomainException("Le montant du reçu doit être strictement positif.");
        if (numeroRecu.Length > 50)
            throw new DomainException("Le numéro de reçu ne peut pas dépasser 50 caractères.");
        if (montant > 9_999_999_999.99m)
            throw new DomainException("Le montant du reçu ne peut pas dépasser 9 999 999 999,99.");
        if (motif is { Length: > 250 })
            throw new DomainException("Le motif ne peut pas dépasser 250 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NumeroRecu = numeroRecu;
        EleveId = eleveId;
        PaiementId = paiementId;
        Montant = montant;
        Motif = motif;
        DateEmission = DateTime.SpecifyKind(dateEmission, DateTimeKind.Utc);
        EmisPar = emisPar;
        Annule = false;
        DateCreation = DateTime.UtcNow;
    }

    public void Annuler(string? motifAnnulation, DateTime maintenant)
    {
        if (Annule)
            throw new DomainException("Ce reçu est déjà annulé.");
        Garde.Longueur(motifAnnulation, 250, "Le motif d'annulation");

        Annule = true;
        MotifAnnulation = motifAnnulation;
        MarquerModifie(maintenant);
    }
}
