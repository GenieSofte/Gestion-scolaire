using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Entities;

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
