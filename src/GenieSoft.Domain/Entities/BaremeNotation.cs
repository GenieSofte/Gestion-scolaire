using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class BaremeNotation : EntiteBase, IEntiteHybrideEtablissement
{
    public decimal NoteMaximale { get; private set; }
    public string? RegleArrondi { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private BaremeNotation()
    {
    }

    public BaremeNotation(decimal noteMaximale, bool systeme, Guid? etablissementId, string? regleArrondi = null)
    {
        if (noteMaximale <= 0)
            throw new DomainException("La note maximale doit être strictement positive.");
        Garde.Montant(noteMaximale, 5, 2, "La note maximale");
        Garde.Longueur(regleArrondi, 20, "La règle d'arrondi");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un barème de notation système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un barème de notation personnalisé doit appartenir à un établissement.");

        Id = Guid.NewGuid();
        NoteMaximale = noteMaximale;
        RegleArrondi = regleArrondi;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
