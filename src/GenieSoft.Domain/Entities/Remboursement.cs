using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Argent rendu à la famille sur le crédit d'un élève (Finances, Travail 1b) : une sortie d'argent avec sa propre pièce,
/// jamais modifiée ni supprimée. Le crédit lui-même se calcule (<see cref="CreditEleve"/>) : seul ce qui sort s'enregistre.</summary>
public sealed class Remboursement : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public decimal Montant { get; private set; }
    public string Motif { get; private set; } = null!;
    public DateTime DateRemboursement { get; private set; }
    public Guid ModePaiementId { get; private set; }
    public string NumeroPiece { get; private set; } = null!;
    public Guid? EffectuePar { get; private set; }

    /// <summary>Travail 12c : l'année scolaire de l'opération (celle qui couvre sa date) ; null pour les données d'avant le rattachement.</summary>
    public Guid? AnneeScolaireId { get; private set; }

    /// <summary>Rattache l'opération à son année (posé à la création par le service, d'après la date).</summary>
    public void RattacherAnnee(Guid? anneeScolaireId) => AnneeScolaireId = anneeScolaireId;

    private Remboursement()
    {
    }

    public Remboursement(Guid etablissementId, Guid eleveId, decimal montant, string? motif, DateTime dateRemboursement, Guid modePaiementId,
        string? numeroPiece, Guid? effectuePar)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        Montant = montant;
        Motif = motif?.Trim()!;
        DateRemboursement = DateTime.SpecifyKind(dateRemboursement, DateTimeKind.Utc);
        ModePaiementId = modePaiementId;
        NumeroPiece = numeroPiece?.Trim()!;
        EffectuePar = effectuePar;
        DateCreation = DateTime.UtcNow;
        Verifier(this);
    }

    /// <summary>Règles du constructeur.</summary>
    private static void Verifier(Remboursement r)
    {
        if (r.EleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (r.ModePaiementId == Guid.Empty)
            throw new DomainException("Choisissez comment l'argent est rendu.");
        if (r.Montant <= 0)
            throw new DomainException("Le montant à rembourser doit être supérieur à 0.");
        Garde.FcfaEntier(r.Montant);
        if (string.IsNullOrWhiteSpace(r.Motif))
            throw new DomainException("Indiquez le motif : il restera au journal.");
        if (string.IsNullOrWhiteSpace(r.NumeroPiece))
            throw new DomainException("Le numéro de la pièce de remboursement est obligatoire.");
        Garde.Longueur(r.Motif, 250, "Le motif");
        Garde.Longueur(r.NumeroPiece, 50, "Le numéro de pièce");
    }
}
