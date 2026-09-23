using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class NiveauClasse : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public Cycle Cycle { get; private set; }

    private NiveauClasse()
    {
    }

    public NiveauClasse(Guid etablissementId, string nom, Cycle cycle)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du niveau de classe est obligatoire.");
        Garde.Longueur(nom, 50, "Le nom du niveau de classe");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        Cycle = cycle;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Renomme le niveau. Le cycle n'est volontairement pas modifiable ici :
    /// le déplacer d'un cycle à l'autre après coup changerait le sens des classes qui
    /// le référencent déjà — créer un nouveau niveau est le chemin prévu pour ce cas.</summary>
    public void Modifier(string nom, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du niveau de classe est obligatoire.");

        Nom = nom;
        MarquerModifie(maintenant);
    }
}
