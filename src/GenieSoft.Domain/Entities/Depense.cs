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

    /// <summary>Paiement d'un salaire (spec 2026-11-03) : l'enseignant payé, le mois payé (1er jour, UTC), les heures d'un salaire horaire.</summary>
    public Guid? EnseignantId { get; private set; }

    /// <summary>Travail 12c : l'année scolaire de l'opération (celle qui couvre sa date) ; null pour les données d'avant le rattachement.</summary>
    public Guid? AnneeScolaireId { get; private set; }

    /// <summary>Rattache l'opération à son année (posé à la création par le service, d'après la date).</summary>
    public void RattacherAnnee(Guid? anneeScolaireId) => AnneeScolaireId = anneeScolaireId;
    public DateTime? MoisPaye { get; private set; }
    public decimal? NombreHeures { get; private set; }

    public const decimal NombreHeuresMax = 400m;

    private Depense()
    {
    }

    public Depense(
        Guid etablissementId, Guid categorieDepenseId, Guid modePaiementId, decimal montant, DateTime dateDepense,
        string fournisseur, string? referenceFacture, string? cheminJustificatif, string? description, Guid? enregistrePar,
        Guid? enseignantId = null, DateTime? moisPaye = null, decimal? nombreHeures = null)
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
        VerifierSalaire(categorieDepenseId, enseignantId, moisPaye, nombreHeures);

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
        EnseignantId = enseignantId;
        MoisPaye = moisPaye is { } mois ? DateTime.SpecifyKind(mois, DateTimeKind.Utc) : null;
        NombreHeures = nombreHeures;
        Annulee = false;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Plafond d'un salaire mensuel : le total payé pour le mois (paiements non annulés) ne dépasse pas le salaire prévu.
    /// Contrôlé sur le poste au paiement et rejoué par le serveur au push.</summary>
    public static void VerifierPlafondSalaireMensuel(decimal salairePrevu, decimal dejaPaye, decimal montant, DateTime moisPaye, string enseignant)
    {
        var reste = salairePrevu - dejaPaye;
        if (reste <= 0)
            throw new DomainException(
                $"Le salaire de {moisPaye.ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))} de {enseignant} est déjà entièrement payé.");
        if (montant > reste)
            throw new DomainException($"Le montant dépasse le reste à payer ({reste.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))} FCFA).");
    }

    /// <summary>Cohérence catégorie / enseignant / mois / heures, rejouée par le serveur au push (la fusion contourne le constructeur).</summary>
    public static void VerifierSalaire(Guid categorieDepenseId, Guid? enseignantId, DateTime? moisPaye, decimal? nombreHeures)
    {
        var estSalaire = categorieDepenseId == CategorieDepense.IdSalairesEnseignants;
        if (estSalaire && (enseignantId is null || enseignantId == Guid.Empty))
            throw new DomainException("Un salaire doit indiquer l'enseignant payé.");
        if (!estSalaire && enseignantId is not null)
            throw new DomainException("Seule la catégorie « Salaires des enseignants » désigne un enseignant.");
        if (!estSalaire && (moisPaye is not null || nombreHeures is not null))
            throw new DomainException("Le mois payé et les heures ne concernent que les salaires des enseignants.");
        if (estSalaire && moisPaye is null)
            throw new DomainException("Un salaire doit indiquer le mois payé.");
        if (moisPaye is { } mois && (mois.Day != 1 || mois.TimeOfDay != TimeSpan.Zero))
            throw new DomainException("Le mois payé doit être le premier jour du mois.");
        if (nombreHeures is { } heures)
        {
            if (heures < 0 || heures > NombreHeuresMax)
                throw new DomainException($"Le nombre d'heures doit être compris entre 0 et {NombreHeuresMax:0}.");
            Garde.Montant(heures, 6, 2, "Le nombre d'heures");
        }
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
