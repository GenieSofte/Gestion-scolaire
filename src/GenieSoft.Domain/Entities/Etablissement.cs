using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Etablissement : EntiteBase
{
    public Guid PaysId { get; private set; }
    public string Nom { get; private set; } = null!;
    public Secteur Secteur { get; private set; }
    public string? Ville { get; private set; }
    public string? Region { get; private set; }
    public bool Actif { get; private set; }
    public string? LogoUrl { get; private set; }
    public string? Telephone { get; private set; }
    public string? Email { get; private set; }
    public string? NomSignataire { get; private set; }
    public string? FonctionSignataire { get; private set; }
    public string? NumeroAgrement { get; private set; }
    public int Version { get; private set; }

    /// <summary>Nombre maximal d'appareils autorisés pour cet établissement — `null` =
    /// illimité (validation manuelle de chaque appareil dans tous les cas en V1, voir
    /// docs/superpowers/specs/2026-10-12-licence-appareil-design.md). Jamais lu par la
    /// logique de blocage en V1 : posé maintenant pour éviter une 2e migration le jour où
    /// une grille tarifaire par paliers est décidée.</summary>
    public int? MaxAppareils { get; private set; }

    // ---------- Paramètres académiques (2026-09-21, refonte Paramètres) ----------
    public decimal SeuilMoyennePassage { get; private set; } = 10m;
    public int DelaiJustificationAbsenceJours { get; private set; } = 5;
    public int CapaciteMaxClasse { get; private set; } = 60;
    public bool BlocageBulletinSiImpaye { get; private set; } = true;
    public bool GenerationMatriculeAutomatique { get; private set; } = true;

    public bool EstSuspendu { get; private set; }
    public string? MotifSuspension { get; private set; }
    public DateTime? DateSuspension { get; private set; }

    private Etablissement()
    {
    }

    public Etablissement(Guid paysId, string nom, Secteur secteur)
    {
        if (paysId == Guid.Empty)
            throw new DomainException("Le pays est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'établissement est obligatoire.");
        Garde.Longueur(nom, 200, "Le nom de l'établissement");

        Id = Guid.NewGuid();
        PaysId = paysId;
        Nom = nom;
        Secteur = secteur;
        Actif = true;
        Version = 1;
        DateCreation = DateTime.UtcNow;
    }

    public void ModifierIdentite(string nom, string? ville, string? region, string? telephone, string? email,
        string? logoUrl, string? nomSignataire, string? fonctionSignataire, string? numeroAgrement, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'établissement est obligatoire.");
        Garde.Longueur(nom, 200, "Le nom de l'établissement");
        Garde.Longueur(ville, 100, "La ville");
        Garde.Longueur(region, 100, "La région");
        Garde.Longueur(telephone, 30, "Le téléphone");
        Garde.Longueur(email, 200, "L'e-mail");
        Garde.Longueur(nomSignataire, 200, "Le nom du signataire");
        Garde.Longueur(fonctionSignataire, 200, "La fonction du signataire");
        Garde.Longueur(numeroAgrement, 100, "Le numéro d'agrément");
        if (!string.IsNullOrWhiteSpace(NumeroAgrement) && numeroAgrement != NumeroAgrement)
            throw new DomainException("Le numéro d'agrément est déjà défini et ne peut plus être modifié.");

        Nom = nom;
        Ville = ville;
        Region = region;
        Telephone = telephone;
        Email = email;
        LogoUrl = logoUrl;
        NomSignataire = nomSignataire;
        FonctionSignataire = fonctionSignataire;
        NumeroAgrement = numeroAgrement;
        Version++;
        MarquerModifie(maintenant);
    }

    public void ModifierParametresAcademiques(
        decimal seuilMoyennePassage, int delaiJustificationAbsenceJours, int capaciteMaxClasse,
        bool blocageBulletinSiImpaye, bool generationMatriculeAutomatique, DateTime maintenant)
    {
        if (seuilMoyennePassage is < 0 or > 20)
            throw new DomainException("Le seuil de moyenne pour le passage doit être compris entre 0 et 20.");
        if (delaiJustificationAbsenceJours < 0)
            throw new DomainException("Le délai de justification d'une absence ne peut pas être négatif.");
        if (delaiJustificationAbsenceJours > 365)
            throw new DomainException("Le délai de justification d'une absence ne peut pas dépasser 365 jours.");
        if (capaciteMaxClasse <= 0)
            throw new DomainException("La capacité maximale d'une classe doit être strictement positive.");
        if (capaciteMaxClasse > 500)
            throw new DomainException("La capacité maximale d'une classe ne peut pas dépasser 500 élèves.");

        SeuilMoyennePassage = seuilMoyennePassage;
        DelaiJustificationAbsenceJours = delaiJustificationAbsenceJours;
        CapaciteMaxClasse = capaciteMaxClasse;
        BlocageBulletinSiImpaye = blocageBulletinSiImpaye;
        GenerationMatriculeAutomatique = generationMatriculeAutomatique;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Coupe tout accès à l'Api pour cet établissement — vérifié
    /// exclusivement à l'émission du jeton JWT (AuthentifierUtilisateurHandler),
    /// jamais en continu : une session déjà ouverte n'est jamais interrompue
    /// (voir docs/superpowers/specs/2026-10-13-suspension-etablissement-design.md).
    /// Jamais invoquée via le compte JWT de l'établissement lui-même — exclusivement
    /// depuis le dashboard de contrôle, à clé secrète dédiée.</summary>
    public void Suspendre(string motif, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(motif))
            throw new DomainException("Le motif de suspension est obligatoire.");
        Garde.Longueur(motif, 500, "Le motif de suspension");

        EstSuspendu = true;
        MotifSuspension = motif;
        DateSuspension = maintenant;
        Version++;
        MarquerModifie(maintenant);
    }

    public void Reactiver(DateTime maintenant)
    {
        EstSuspendu = false;
        MotifSuspension = null;
        DateSuspension = null;
        Version++;
        MarquerModifie(maintenant);
    }
}
