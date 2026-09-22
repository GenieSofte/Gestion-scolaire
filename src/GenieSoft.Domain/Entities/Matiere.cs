using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Matiere : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? Code { get; private set; }

    private Matiere()
    {
    }

    public Matiere(Guid etablissementId, string nom, string? code = null)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la matière est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de la matière ne doit pas dépasser 100 caractères.");
        if (code is { Length: > 30 })
            throw new DomainException("Le code de la matière ne doit pas dépasser 30 caractères.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        Code = code;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(string nom, string? code, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la matière est obligatoire.");

        Nom = nom;
        Code = code;
        MarquerModifie(maintenant);
    }
}
