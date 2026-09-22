using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Entities;

/// <summary>
/// Décision enregistrée (feuille de route de synchronisation, étape 6,
/// sous-projet 2, lot 3) : cette entité est enregistrée dans
/// EntitesSynchronisables comme n'importe quelle autre, donc écrivable par
/// PousserChangementsHandler exactement de la même façon (un appareil
/// authentifié pour son établissement peut créer/modifier des lignes de son
/// propre journal d'audit). C'est un choix assumé, pas un oubli : un journal
/// d'audit créé hors ligne doit se synchroniser comme le reste pour rester
/// utile, et la valeur de l'audit ici est la traçabilité (qui a modifié quoi,
/// quand), pas une garantie d'inviolabilité contre l'appareil qui l'écrit
/// lui-même — un appareil compromis pourrait déjà modifier la Note qu'il
/// journalise. Point à revisiter si un usage futur exige un vrai journal
/// inviolable (ex. écriture serveur uniquement).
/// </summary>
public sealed class JournalAuditNotes : EntiteEtablissement
{
    public Guid NoteId { get; private set; }
    public string Action { get; private set; } = null!;
    public decimal? AncienneValeur { get; private set; }
    public decimal? NouvelleValeur { get; private set; }
    public string? Motif { get; private set; }
    public Guid EffectuePar { get; private set; }

    private JournalAuditNotes()
    {
    }

    public JournalAuditNotes(
        Guid etablissementId,
        Guid noteId,
        string action,
        Guid effectuePar,
        DateTime horodatage,
        decimal? ancienneValeur = null,
        decimal? nouvelleValeur = null,
        string? motif = null)
    {
        Garde.Longueur(action, 50, "L'action");
        Garde.Longueur(motif, 500, "Le motif");
        if (ancienneValeur.HasValue)
            Garde.Montant(ancienneValeur.Value, 5, 2, "L'ancienne valeur");
        if (nouvelleValeur.HasValue)
            Garde.Montant(nouvelleValeur.Value, 5, 2, "La nouvelle valeur");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NoteId = noteId;
        Action = action;
        EffectuePar = effectuePar;
        AncienneValeur = ancienneValeur;
        NouvelleValeur = nouvelleValeur;
        Motif = motif;
        DateCreation = horodatage;
    }
}
