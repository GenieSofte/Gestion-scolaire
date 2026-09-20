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
