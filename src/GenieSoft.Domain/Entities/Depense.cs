using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Une dépense de l'établissement (facture d'eau, d'électricité, travaux, fournitures…) —
/// audit équipe pluridisciplinaire dédié à l'interface principale du module Finances (RAPPORT.md) :
/// jusqu'ici, le module ne traçait que l'argent qui rentre (Paiement/Recu), jamais celui qui sort.</summary>
public sealed class Depense : EntiteEtablissement
{
    public Guid CategorieDepenseId { get; private set; }
    public Guid ModePaiementId { get; private set; }
    public decimal Montant { get; private set; }
    public DateTime DateDepense { get; private set; }
    public string Fournisseur { get; private set; } = null!;
    public string? ReferenceFacture { get; private set; }
    public string? CheminJustificatif { get; private set; }
    public string? Description { get; private set; }
    public Guid? EnregistrePar { get; private set; }
    public bool Annulee { get; private set; }
    public string? MotifAnnulation { get; private set; }

    private Depense()
    {
    }

    public Depense(
        Guid etablissementId, Guid categorieDepenseId, Guid modePaiementId, decimal montant, DateTime dateDepense,
        string fournisseur, string? referenceFacture, string? cheminJustificatif, string? description, Guid? enregistrePar)
    {
        if (categorieDepenseId == Guid.Empty)
            throw new DomainException("La catégorie de la dépense est obligatoire.");
        if (modePaiementId == Guid.Empty)
            throw new DomainException("Le mode de paiement de la dépense est obligatoire.");
        if (montant <= 0)
            throw new DomainException("Le montant de la dépense doit être strictement positif.");
        if (string.IsNullOrWhiteSpace(fournisseur))
            throw new DomainException("Le fournisseur ou bénéficiaire de la dépense est obligatoire.");
        Garde.Montant(montant, 12, 2, "Le montant de la dépense");
        Garde.Longueur(fournisseur, 150, "Le fournisseur ou bénéficiaire");
        Garde.Longueur(referenceFacture, 50, "La référence de facture");
        Garde.Longueur(cheminJustificatif, 500, "Le chemin du justificatif");
        Garde.Longueur(description, 250, "La description");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        CategorieDepenseId = categorieDepenseId;
        ModePaiementId = modePaiementId;
        Montant = montant;
        DateDepense = DateTime.SpecifyKind(dateDepense, DateTimeKind.Utc);
        Fournisseur = fournisseur;
        ReferenceFacture = referenceFacture;
        CheminJustificatif = cheminJustificatif;
        Description = description;
        EnregistrePar = enregistrePar;
        Annulee = false;
        DateCreation = DateTime.UtcNow;
    }

    public void Annuler(string motifAnnulation, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Cette dépense est déjà annulée.");
        if (string.IsNullOrWhiteSpace(motifAnnulation))
            throw new DomainException("Le motif d'annulation est obligatoire.");
        Garde.Longueur(motifAnnulation, 250, "Le motif d'annulation");

        Annulee = true;
        MotifAnnulation = motifAnnulation;
        MarquerModifie(maintenant);
    }
}
