using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Filiere : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public Guid TypeFiliereId { get; private set; }

    private Filiere()
    {
    }

    public Filiere(Guid etablissementId, string nom, Guid typeFiliereId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la filière est obligatoire.");
        if (typeFiliereId == Guid.Empty)
            throw new DomainException("Le type de filière est obligatoire.");
        Garde.Longueur(nom, 150, "Le nom de la filière");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        TypeFiliereId = typeFiliereId;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Renomme la filière. Le type de filière n'est volontairement pas
    /// modifiable ici, même raison que NiveauClasse.Modifier.</summary>
    public void Modifier(string nom, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la filière est obligatoire.");

        Nom = nom;
        MarquerModifie(maintenant);
    }
}
