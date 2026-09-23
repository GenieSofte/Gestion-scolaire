using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class MotifAbsence : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private MotifAbsence()
    {
    }

    public MotifAbsence(string code, string libelle, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du motif d'absence est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du motif d'absence est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un motif d'absence système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un motif d'absence personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code");
        Garde.Longueur(libelle, 150, "Le libellé");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
