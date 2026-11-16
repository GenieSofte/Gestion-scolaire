using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Echeancier : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }

    /// <summary>Année scolaire du frais (RAPPORT.md §153) : les doublons se contrôlent par année, pour que la rentrée suivante reparte de zéro.
    /// Obligatoire à la création ; null seulement pour une ligne ancienne que la migration n'a pas pu rattacher (école sans aucune année)
    /// ou poussée par un ancien poste avant que le serveur ne la complète.</summary>
    public Guid? AnneeScolaireId { get; private set; }
    public decimal MontantTotal { get; private set; }
    public DateTime? Echeance { get; private set; }
    public decimal MontantPaye { get; private set; }
    public decimal Solde { get; private set; }
    public StatutEcheancier Statut { get; private set; }

    /// <summary>Remise accordée sur ce frais (bourse, réduction familiale, etc.),
    /// 0 par défaut — jamais négative, jamais supérieure à <see cref="MontantTotal"/>.
    /// Ajoutée le 2026-10-07 (audit dédié) : jusqu'ici, une réduction ne pouvait se
    /// faire qu'en saisissant directement un <see cref="MontantTotal"/> plus bas,
    /// sans aucune trace de pourquoi. <see cref="Solde"/> se calcule désormais sur
    /// le montant NET (MontantTotal - MontantReduction), le montant brut restant
    /// affiché séparément pour la traçabilité.</summary>
    public decimal MontantReduction { get; private set; }

    /// <summary>Motif de la réduction — obligatoire si <see cref="MontantReduction"/>
    /// {'>'} 0, même rigueur que <see cref="Depense.MotifAnnulation"/>/<see cref="Recu.MotifAnnulation"/>.</summary>
    public string? MotifReduction { get; private set; }

    private Echeancier()
    {
    }

    public Echeancier(
        Guid etablissementId, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, Guid anneeScolaireId, decimal montantTotal, DateTime? echeance,
        decimal montantReduction = 0m, string? motifReduction = null)
    {
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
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
        if (montantReduction < 0)
            throw new DomainException("Le montant de la réduction ne peut pas être négatif.");
        if (montantReduction > montantTotal)
            throw new DomainException("Le montant de la réduction ne peut pas dépasser le montant total.");
        if (montantReduction > 0 && string.IsNullOrWhiteSpace(motifReduction))
            throw new DomainException("Le motif de la réduction est obligatoire.");
        Garde.Longueur(motifReduction, 250, "Le motif de la réduction");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        AnneeScolaireId = anneeScolaireId;
        MontantTotal = montantTotal;
        Echeance = echeance.HasValue ? DateTime.SpecifyKind(echeance.Value, DateTimeKind.Utc) : null;
        MontantPaye = 0m;
        MontantReduction = montantReduction;
        MotifReduction = montantReduction > 0 ? motifReduction!.Trim() : null;
        Solde = montantTotal - montantReduction;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie les termes de l'échéancier (montant, échéance, réduction) — refusé dès
    /// qu'un paiement a été enregistré, même partiel, pour éviter de corriger en silence un
    /// document déjà engagé envers l'élève/sa famille. Au-delà de cette garde, revalide les mêmes
    /// règles que le constructeur et recalcule <see cref="Solde"/>/<see cref="Statut"/>.</summary>
    public void Modifier(decimal montantTotal, DateTime? echeance, decimal montantReduction, string? motifReduction, DateTime maintenant)
    {
        if (MontantPaye > 0m)
            throw new DomainException("Cet échéancier a déjà reçu un paiement, il ne peut plus être modifié.");
        if (montantTotal <= 0)
            throw new DomainException("Le montant total doit être strictement positif.");
        if (montantTotal > 9_999_999_999.99m)
            throw new DomainException("Le montant total ne peut pas dépasser 9 999 999 999,99.");
        if (montantReduction < 0)
            throw new DomainException("Le montant de la réduction ne peut pas être négatif.");
        if (montantReduction > montantTotal)
            throw new DomainException("Le montant de la réduction ne peut pas dépasser le montant total.");
        if (montantReduction > 0 && string.IsNullOrWhiteSpace(motifReduction))
            throw new DomainException("Le motif de la réduction est obligatoire.");
        Garde.Longueur(motifReduction, 250, "Le motif de la réduction");

        MontantTotal = montantTotal;
        Echeance = echeance.HasValue ? DateTime.SpecifyKind(echeance.Value, DateTimeKind.Utc) : null;
        MontantReduction = montantReduction;
        MotifReduction = montantReduction > 0 ? motifReduction!.Trim() : null;
        Solde = montantTotal - montantReduction;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }

    /// <summary>Anti-doublon par année (RAPPORT.md §89 et §152, rendues annuelles au §153) : un seul échéancier par élève × type × période ×
    /// année ; pour un type payé une seule fois par an (<paramref name="typeAnnuel"/>), un seul par élève × type × année, quelle que soit la
    /// période. Les échéanciers archivés et <paramref name="ignorerId"/> ne comptent pas. Renvoie le motif du refus, ou null.</summary>
    public static string? MotifDoublon(
        IEnumerable<Echeancier> existants, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, Guid? anneeScolaireId, bool typeAnnuel,
        Guid? ignorerId = null)
    {
        var memeAnnee = existants.Where(e => e.Id != ignorerId && !e.EstSupprime && e.EleveId == eleveId && e.TypeFraisId == typeFraisId
                                             && e.AnneeScolaireId == anneeScolaireId).ToList();
        if (typeAnnuel && memeAnnee.Count > 0)
            return "Cet élève a déjà cet échéancier pour cette année scolaire, et ce frais se paie une seule fois par an. Modifiez-le plutôt que d'en créer un second.";
        if (memeAnnee.Any(e => e.PeriodeFraisId == periodeFraisId))
            return "Un échéancier existe déjà pour cet élève, ce type de frais et cette période sur cette année scolaire. Modifiez-le plutôt que d'en créer un second.";
        return null;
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
        Solde = MontantTotal - MontantReduction - MontantPaye;
        Statut = Solde <= 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }
}
