using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Classe : EntiteEtablissement
{
    public string Nom { get; private set; } = null!;
    public Guid NiveauClasseId { get; private set; }
    public Guid? FiliereId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public int? Capacite { get; private set; }
    public Cycle Cycle { get; private set; }
    public TypeEnseignement TypeEnseignement { get; private set; }
    public string? Salle { get; private set; }

    private Classe()
    {
    }

    public Classe(
        Guid etablissementId,
        string nom,
        Guid niveauClasseId,
        Guid anneeScolaireId,
        Cycle cycle,
        TypeEnseignement typeEnseignement,
        Guid? filiereId = null,
        int? capacite = null,
        string? salle = null)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la classe est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de la classe ne doit pas dépasser 100 caractères.");
        if (niveauClasseId == Guid.Empty)
            throw new DomainException("Le niveau de classe est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (capacite.HasValue && capacite.Value <= 0)
            throw new DomainException("La capacité doit être supérieure à zéro.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        NiveauClasseId = niveauClasseId;
        AnneeScolaireId = anneeScolaireId;
        Cycle = cycle;
        TypeEnseignement = typeEnseignement;
        FiliereId = filiereId;
        Capacite = capacite;
        Salle = salle;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie les champs mutables d'une classe existante. Niveau,
    /// année scolaire, type d'enseignement et filière ne changent PAS ici :
    /// ce sont des attributs structurels de la classe (changer le niveau
    /// reviendrait à en faire une autre classe), pas des attributs
    /// descriptifs — même distinction que CreneauEdt.Modifier, qui ne touche
    /// jamais ClasseId/AnneeScolaireId.</summary>
    public void Modifier(string nom, Cycle cycle, int? capacite, string? salle, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la classe est obligatoire.");

        Nom = nom;
        Cycle = cycle;
        Capacite = capacite;
        Salle = salle;
        MarquerModifie(maintenant);
    }
}
