using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Un stage en entreprise d'un élève de filière professionnelle
/// (Classe.TypeEnseignement == Professionnel, vérifié par l'Application, pas
/// ici — cette entité ne connaît pas Classe). ClasseId et AnneeScolaireId
/// sont enregistrés au moment de la création, pas dérivés de l'inscription
/// courante de l'élève : un stage garde la classe où il a eu lieu même si
/// l'élève change de classe l'année suivante.</summary>
public sealed class Stage : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid ClasseId { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public string NomEntreprise { get; private set; } = null!;
    public string? AdresseEntreprise { get; private set; }
    public string ThemeStage { get; private set; } = null!;
    public Guid EnseignantTuteurId { get; private set; }
    public string NomMaitreStage { get; private set; } = null!;
    public string? TelephoneMaitreStage { get; private set; }
    public string? EmailMaitreStage { get; private set; }
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }
    public decimal? NoteFinale { get; private set; }
    public decimal NoteSur { get; private set; }
    public string? Appreciation { get; private set; }

    private Stage()
    {
    }

    public Stage(
        Guid etablissementId,
        Guid eleveId,
        Guid classeId,
        Guid anneeScolaireId,
        string nomEntreprise,
        string? adresseEntreprise,
        string themeStage,
        Guid enseignantTuteurId,
        string nomMaitreStage,
        string? telephoneMaitreStage,
        string? emailMaitreStage,
        DateTime dateDebut,
        DateTime dateFin,
        decimal noteSur = 20)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomEntreprise))
            throw new DomainException("Le nom de l'entreprise est obligatoire.");
        if (string.IsNullOrWhiteSpace(themeStage))
            throw new DomainException("Le thème du stage est obligatoire.");
        if (enseignantTuteurId == Guid.Empty)
            throw new DomainException("Le tuteur pédagogique est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomMaitreStage))
            throw new DomainException("Le nom du maître de stage est obligatoire.");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");
        if (noteSur <= 0)
            throw new DomainException("Le barème doit être strictement positif.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        ClasseId = classeId;
        AnneeScolaireId = anneeScolaireId;
        NomEntreprise = nomEntreprise;
        AdresseEntreprise = adresseEntreprise;
        ThemeStage = themeStage;
        EnseignantTuteurId = enseignantTuteurId;
        NomMaitreStage = nomMaitreStage;
        TelephoneMaitreStage = telephoneMaitreStage;
        EmailMaitreStage = emailMaitreStage;
        DateDebut = dateDebut;
        DateFin = dateFin;
        NoteSur = noteSur;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Élève, classe, année scolaire et barème n'en font pas partie :
    /// attributs structurels, pas descriptifs (même convention que
    /// Classe.Modifier côté domaine).</summary>
    public void Modifier(
        string nomEntreprise,
        string? adresseEntreprise,
        string themeStage,
        Guid enseignantTuteurId,
        string nomMaitreStage,
        string? telephoneMaitreStage,
        string? emailMaitreStage,
        DateTime dateDebut,
        DateTime dateFin,
        decimal? noteFinale,
        string? appreciation,
        DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nomEntreprise))
            throw new DomainException("Le nom de l'entreprise est obligatoire.");
        if (string.IsNullOrWhiteSpace(themeStage))
            throw new DomainException("Le thème du stage est obligatoire.");
        if (enseignantTuteurId == Guid.Empty)
            throw new DomainException("Le tuteur pédagogique est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomMaitreStage))
            throw new DomainException("Le nom du maître de stage est obligatoire.");
        if (dateFin <= dateDebut)
            throw new DomainException("La date de fin doit être postérieure à la date de début.");
        if (noteFinale is < 0)
            throw new DomainException("La note ne peut pas être négative.");
        if (noteFinale > NoteSur)
            throw new DomainException($"La note ne peut pas dépasser le barème ({NoteSur}).");

        NomEntreprise = nomEntreprise;
        AdresseEntreprise = adresseEntreprise;
        ThemeStage = themeStage;
        EnseignantTuteurId = enseignantTuteurId;
        NomMaitreStage = nomMaitreStage;
        TelephoneMaitreStage = telephoneMaitreStage;
        EmailMaitreStage = emailMaitreStage;
        DateDebut = dateDebut;
        DateFin = dateFin;
        NoteFinale = noteFinale;
        Appreciation = appreciation;
        MarquerModifie(maintenant);
    }
}
