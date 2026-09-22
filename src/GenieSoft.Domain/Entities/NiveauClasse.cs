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
}
