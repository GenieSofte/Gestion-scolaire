using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Domain.Entities;

public sealed class Note : EntiteEtablissement
{
    public Guid EvaluationId { get; private set; }
    public Guid EleveId { get; private set; }
    public decimal? Valeur { get; private set; }
    public bool Absent { get; private set; }
    public Guid? CreePar { get; private set; }
    public Guid? ModifiePar { get; private set; }

    /// <summary>Note neutralisée (RAPPORT.md §120) : elle reste visible, barrée, mais ne compte plus dans aucune moyenne. Réversible
    /// (<see cref="Retablir"/>). Remplace « supprimer une note », qui détruirait la trace.</summary>
    public bool Neutralisee { get; private set; }

    /// <summary>Pourquoi la note est neutralisée (obligatoire, 250 caractères au plus).</summary>
    public string? MotifNeutralisation { get; private set; }

    public Guid? NeutraliseePar { get; private set; }
    public DateTime? DateNeutralisation { get; private set; }

    private Note()
    {
    }

    public Note(Guid etablissementId, Guid evaluationId, Guid eleveId, decimal? valeur = null, bool absent = false, Guid? creePar = null)
    {
        if (valeur.HasValue)
            Garde.Montant(valeur.Value, 5, 2, "La valeur");
        ExigerEtatCoherent(valeur, absent);

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EvaluationId = evaluationId;
        EleveId = eleveId;
        Valeur = valeur;
        Absent = absent;
        CreePar = creePar;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>La note ne compte plus. Il faut qu'il y ait quelque chose à neutraliser (une valeur ou une absence) et un motif.</summary>
    public void Neutraliser(string motif, Guid par, DateTime maintenant)
    {
        if (Neutralisee)
            throw new DomainException("Cette note est déjà neutralisée.");
        if (!Absent && !Valeur.HasValue)
            throw new DomainException("Cette cellule est « non noté » : elle ne compte déjà pas, il n'y a rien à neutraliser.");

        var motifPropre = TexteNormalise.Nettoyer(motif);
        if (motifPropre.Length == 0)
            throw new DomainException("Le motif de la neutralisation est obligatoire.");
        Garde.Longueur(motifPropre, ReglesNote.LongueurMotifMax, "Le motif");

        Neutralisee = true;
        MotifNeutralisation = motifPropre;
        NeutraliseePar = par;
        DateNeutralisation = maintenant;
        ModifiePar = par;
        MarquerModifie(maintenant);
    }

    /// <summary>La note compte de nouveau. Le motif et l'auteur de la neutralisation restent dans le journal des notes.</summary>
    public void Retablir(Guid par, DateTime maintenant)
    {
        if (!Neutralisee)
            throw new DomainException("Cette note n'est pas neutralisée.");

        Neutralisee = false;
        MotifNeutralisation = null;
        NeutraliseePar = null;
        DateNeutralisation = null;
        ModifiePar = par;
        MarquerModifie(maintenant);
    }

    public void Modifier(decimal? nouvelleValeur, bool absent, Guid modifiePar, DateTime maintenant)
    {
        if (Neutralisee)
            throw new DomainException("Cette note est neutralisée : rétablissez-la avant de la modifier.");
        if (nouvelleValeur.HasValue)
            Garde.Montant(nouvelleValeur.Value, 5, 2, "La valeur");
        ExigerEtatCoherent(nouvelleValeur, absent);

        Valeur = nouvelleValeur;
        Absent = absent;
        ModifiePar = modifiePar;
        MarquerModifie(maintenant);
    }

    /// <summary>Un élève absent n'a pas de note (RAPPORT.md §109, B6) : les deux états sont exclusifs, quelle que soit la voie d'écriture.</summary>
    private static void ExigerEtatCoherent(decimal? valeur, bool absent)
    {
        if (absent && valeur.HasValue)
            throw new DomainException(ReglesNote.Valider(valeur, absent, null).Erreur(ReglesNote.ChampValeur)!);
    }
}
