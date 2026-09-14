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
        int? capacite = null)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la classe est obligatoire.");
        if (niveauClasseId == Guid.Empty)
            throw new DomainException("Le niveau de classe est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Nom = nom;
        NiveauClasseId = niveauClasseId;
        AnneeScolaireId = anneeScolaireId;
        Cycle = cycle;
        TypeEnseignement = typeEnseignement;
        FiliereId = filiereId;
        Capacite = capacite;
        DateCreation = DateTime.UtcNow;
    }
}
