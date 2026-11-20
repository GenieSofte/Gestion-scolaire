using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

public sealed class Evaluation : EntiteEtablissement
{
    public Guid PeriodeId { get; private set; }
    public Guid ClasseId { get; private set; }
    public Guid MatiereId { get; private set; }
    public Guid EnseignantId { get; private set; }
    public Guid TypeEvaluationId { get; private set; }
    public string Nom { get; private set; } = null!;
    public decimal? NoteMaximale { get; private set; }
    public decimal? Coefficient { get; private set; }
    public DateTime DateEvaluation { get; private set; }
    public StatutEvaluation Statut { get; private set; }
    public Guid? SoumisPar { get; private set; }
    public Guid? ValidePar { get; private set; }

    /// <summary>Évaluation annulée (RAPPORT.md §120) : toute la colonne cesse de compter, mais l'évaluation et ses notes restent visibles.
    /// Indépendante du statut (brouillon, soumise, validée) : on peut annuler à tout moment et rétablir ensuite.</summary>
    public bool Annulee { get; private set; }

    /// <summary>Pourquoi l'évaluation est annulée (obligatoire, 250 caractères au plus).</summary>
    public string? MotifAnnulation { get; private set; }

    public Guid? AnnuleePar { get; private set; }
    public DateTime? DateAnnulation { get; private set; }

    private Evaluation()
    {
    }

    public Evaluation(
        Guid etablissementId,
        Guid periodeId,
        Guid classeId,
        Guid matiereId,
        Guid enseignantId,
        Guid typeEvaluationId,
        string nom,
        DateTime dateEvaluation,
        decimal? noteMaximale = null,
        decimal? coefficient = null)
    {
        if (periodeId == Guid.Empty)
            throw new DomainException("La période de notation est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (typeEvaluationId == Guid.Empty)
            throw new DomainException("Le type d'évaluation est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'évaluation est obligatoire.");
        if (nom.Length > 150)
            throw new DomainException("Le nom de l'évaluation ne peut pas dépasser 150 caractères.");
        if (noteMaximale.HasValue && (noteMaximale.Value <= 0 || noteMaximale.Value > 999.99m))
            throw new DomainException("La note maximale doit être comprise entre 0 (exclu) et 999,99.");
        if (coefficient.HasValue && (coefficient.Value <= 0 || coefficient.Value > 999.99m))
            throw new DomainException("Le coefficient doit être compris entre 0 (exclu) et 999,99.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        PeriodeId = periodeId;
        ClasseId = classeId;
        MatiereId = matiereId;
        EnseignantId = enseignantId;
        TypeEvaluationId = typeEvaluationId;
        Nom = nom;
        DateEvaluation = DateTime.SpecifyKind(dateEvaluation, DateTimeKind.Utc);
        NoteMaximale = noteMaximale;
        Coefficient = coefficient;
        Statut = StatutEvaluation.Brouillon;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>L'évaluation ne compte plus. Possible à tout statut ; il faut un motif.</summary>
    public void Annuler(string motif, Guid par, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Cette évaluation est déjà annulée.");

        var resultat = ReglesEvaluation.ValiderMotifAnnulation(motif);
        if (!resultat.EstValide)
            throw new DomainException(resultat.Erreur(ReglesEvaluation.ChampMotif)!);

        Annulee = true;
        MotifAnnulation = TexteNormalise.Nettoyer(motif);
        AnnuleePar = par;
        DateAnnulation = maintenant;
        MarquerModifie(maintenant);
    }

    /// <summary>L'évaluation compte de nouveau. Le motif et l'auteur de l'annulation restent dans le journal d'audit.</summary>
    public void Retablir(DateTime maintenant)
    {
        if (!Annulee)
            throw new DomainException("Cette évaluation n'est pas annulée.");

        Annulee = false;
        MotifAnnulation = null;
        AnnuleePar = null;
        DateAnnulation = null;
        MarquerModifie(maintenant);
    }

    /// <summary>Rouvre une évaluation verrouillée pour corriger une erreur (RAPPORT.md §162) : elle repasse en brouillon et devra être
    /// verrouillée de nouveau. L'auteur, le motif et l'autorisation par mot de passe sont consignés au journal d'audit par l'appelant.</summary>
    public void Rouvrir(string motif, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Une évaluation annulée ne se rouvre pas : rétablissez-la d'abord.");
        if (Statut != StatutEvaluation.Validee)
            throw new DomainException("Seule une évaluation verrouillée peut être rouverte.");

        var resultat = ReglesEvaluation.ValiderMotifReouverture(motif);
        if (!resultat.EstValide)
            throw new DomainException(resultat.Erreur(ReglesEvaluation.ChampMotif)!);

        Statut = StatutEvaluation.Brouillon;
        SoumisPar = null;
        ValidePar = null;
        MarquerModifie(maintenant);
    }

    public void Modifier(string nom, DateTime dateEvaluation, decimal? noteMaximale, decimal? coefficient, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Une évaluation annulée ne se modifie pas : rétablissez-la d'abord.");
        if (Statut != StatutEvaluation.Brouillon)
            throw new DomainException("Seule une évaluation en brouillon peut être modifiée.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'évaluation est obligatoire.");

        Nom = nom;
        DateEvaluation = DateTime.SpecifyKind(dateEvaluation, DateTimeKind.Utc);
        NoteMaximale = noteMaximale;
        Coefficient = coefficient;
        MarquerModifie(maintenant);
    }

    public void Soumettre(Guid soumisPar, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Une évaluation annulée ne peut pas être soumise : rétablissez-la d'abord.");
        if (Statut != StatutEvaluation.Brouillon)
            throw new DomainException("Seule une évaluation en brouillon peut être soumise.");

        Statut = StatutEvaluation.Soumise;
        SoumisPar = soumisPar;
        MarquerModifie(maintenant);
    }

    public void Valider(Guid validePar, DateTime maintenant)
    {
        if (Annulee)
            throw new DomainException("Une évaluation annulée ne peut pas être validée : rétablissez-la d'abord.");
        if (Statut != StatutEvaluation.Soumise)
            throw new DomainException("Seule une évaluation soumise peut être validée.");

        Statut = StatutEvaluation.Validee;
        ValidePar = validePar;
        MarquerModifie(maintenant);
    }
}
