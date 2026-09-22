using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeFrais : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? Code { get; private set; }
    public bool Obligatoire { get; private set; }
    public bool Recurrent { get; private set; }
    public decimal? MontantDefaut { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private TypeFrais()
    {
    }

    public TypeFrais(string nom, string? code, bool obligatoire, bool recurrent, decimal? montantDefaut, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de frais est obligatoire.");
        if (montantDefaut.HasValue && montantDefaut.Value <= 0)
            throw new DomainException("Le montant par défaut doit être strictement positif.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type de frais système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type de frais personnalisé doit appartenir à un établissement.");
        Garde.Longueur(nom, 150, "Le nom du type de frais");
        Garde.Longueur(code, 50, "Le code du type de frais");
        if (montantDefaut.HasValue)
            Garde.Montant(montantDefaut.Value, 12, 2, "Le montant par défaut");

        Id = Guid.NewGuid();
        Nom = nom;
        Code = code;
        Obligatoire = obligatoire;
        Recurrent = recurrent;
        MontantDefaut = montantDefaut;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
