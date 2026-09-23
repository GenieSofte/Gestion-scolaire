using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class CreneauEdt : EntiteEtablissement
{
    public Guid ClasseId { get; private set; }
    public Guid MatiereId { get; private set; }
    public Guid EnseignantId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public int JourSemaine { get; private set; }
    public TimeSpan HeureDebut { get; private set; }
    public TimeSpan HeureFin { get; private set; }
    public string? Salle { get; private set; }

    private CreneauEdt()
    {
    }

    public CreneauEdt(
        Guid etablissementId,
        Guid classeId,
        Guid matiereId,
        Guid enseignantId,
        Guid anneeScolaireId,
        int jourSemaine,
        TimeSpan heureDebut,
        TimeSpan heureFin,
        string? salle = null)
    {
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (jourSemaine is < 1 or > 7)
            throw new DomainException("Le jour de la semaine doit être compris entre 1 et 7.");
        if (heureFin <= heureDebut)
            throw new DomainException("L'heure de fin doit être postérieure à l'heure de début.");
        Garde.Longueur(salle, 100, "La salle");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        ClasseId = classeId;
        MatiereId = matiereId;
        EnseignantId = enseignantId;
        AnneeScolaireId = anneeScolaireId;
        JourSemaine = jourSemaine;
        HeureDebut = heureDebut;
        HeureFin = heureFin;
        Salle = salle;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(Guid matiereId, Guid enseignantId, int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin, string? salle, DateTime maintenant)
    {
        if (matiereId == Guid.Empty)
            throw new DomainException("La matière est obligatoire.");
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant est obligatoire.");
        if (jourSemaine is < 1 or > 7)
            throw new DomainException("Le jour de la semaine doit être compris entre 1 et 7.");
        if (heureFin <= heureDebut)
            throw new DomainException("L'heure de fin doit être postérieure à l'heure de début.");
        Garde.Longueur(salle, 100, "La salle");

        MatiereId = matiereId;
        EnseignantId = enseignantId;
        JourSemaine = jourSemaine;
        HeureDebut = heureDebut;
        HeureFin = heureFin;
        Salle = salle;
        MarquerModifie(maintenant);
    }
}
