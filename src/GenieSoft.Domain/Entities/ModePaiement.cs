using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class ModePaiement : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private ModePaiement()
    {
    }

    public ModePaiement(string code, string libelle, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du mode de paiement est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du mode de paiement est obligatoire.");
        if (code.Length > 50)
            throw new DomainException("Le code du mode de paiement ne peut pas dépasser 50 caractères.");
        if (libelle.Length > 150)
            throw new DomainException("Le libellé du mode de paiement ne peut pas dépasser 150 caractères.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un mode de paiement système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un mode de paiement personnalisé doit appartenir à un établissement.");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
