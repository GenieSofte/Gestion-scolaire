using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Eleve : EntiteEtablissement
{
    /// <summary>Longueur maximale de l'adresse (Domaine, validateurs, configuration de colonne et écrans s'alignent dessus).</summary>
    public const int LongueurAdresseMax = 250;

    /// <summary>Facultatif (RAPPORT.md §221) : null = élève sans matricule. Unique dans l'établissement quand il est rempli.</summary>
    public string? NumeroMatricule { get; private set; }
    public string Prenom { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public DateTime DateNaissance { get; private set; }
    public string? Sexe { get; private set; }
    public Guid StatutEleveId { get; private set; }
    public bool Actif { get; private set; }
    public string? LieuNaissance { get; private set; }
    public string? EtablissementPrecedent { get; private set; }

    /// <summary>Nom du fichier photo dans le dossier local "photos" (jamais
    /// un chemin complet — voir IServicePhotoEleve) : synchronisé comme
    /// n'importe quel autre champ scalaire (HorodatageChampsInterceptor,
    /// PousserChangementsHandler sont génériques, voir RAPPORT.md §39),
    /// mais le FICHIER lui-même ne l'est pas encore — seul cet appareil
    /// affiche la vraie photo tant que la synchronisation de fichiers
    /// n'existe pas.</summary>
    public string? PhotoNomFichier { get; private set; }

    /// <summary>Adresse de résidence de l'élève, en texte libre (quartier, ville). Facultative ; ajoutée le 2026-10-15
    /// (RAPPORT.md §105-§106) : l'écran affichait jusque-là une adresse écrite en dur, la même pour tous les élèves.</summary>
    public string? Adresse { get; private set; }

    private Eleve()
    {
    }

    public Eleve(
        Guid etablissementId,
        string? numeroMatricule,
        string prenom,
        string nom,
        DateTime dateNaissance,
        Guid statutEleveId,
        string? sexe = null,
        string? lieuNaissance = null,
        string? etablissementPrecedent = null,
        string? photoNomFichier = null,
        string? adresse = null)
    {
        numeroMatricule = NormaliserMatricule(numeroMatricule);
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'élève est obligatoire.");
        if (prenom.Length > 100)
            throw new DomainException("Le prénom de l'élève ne doit pas dépasser 100 caractères.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'élève est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de l'élève ne doit pas dépasser 100 caractères.");
        if (statutEleveId == Guid.Empty)
            throw new DomainException("Le statut de l'élève est obligatoire.");
        if (sexe is { Length: > 10 })
            throw new DomainException("Le sexe de l'élève ne doit pas dépasser 10 caractères.");
        Garde.Longueur(lieuNaissance, 100, "Le lieu de naissance de l'élève");
        Garde.Longueur(etablissementPrecedent, 150, "L'établissement précédent de l'élève");
        Garde.Longueur(photoNomFichier, 260, "Le nom du fichier photo de l'élève");
        Garde.Longueur(adresse, LongueurAdresseMax, "L'adresse de l'élève");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        NumeroMatricule = numeroMatricule;
        Prenom = prenom;
        Nom = nom;
        DateNaissance = DateTime.SpecifyKind(dateNaissance, DateTimeKind.Utc);
        StatutEleveId = statutEleveId;
        Sexe = sexe;
        LieuNaissance = lieuNaissance;
        EtablissementPrecedent = etablissementPrecedent;
        PhotoNomFichier = photoNomFichier;
        Adresse = adresse;
        Actif = true;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Reconstruit un élève reçu par synchronisation, en conservant
    /// l'identifiant généré côté client — sans cet identifiant partagé,
    /// deux appareils ne peuvent jamais reconnaître le même élève créé
    /// hors-ligne (protocole push/pull, voir MoteurSynchronisation et
    /// PousserChangementsHandler).</summary>
    public Eleve(
        Guid id,
        Guid etablissementId,
        string? numeroMatricule,
        string prenom,
        string nom,
        DateTime dateNaissance,
        Guid statutEleveId,
        string? sexe = null,
        string? lieuNaissance = null,
        string? etablissementPrecedent = null,
        string? photoNomFichier = null,
        string? adresse = null)
        : this(etablissementId, numeroMatricule, prenom, nom, dateNaissance, statutEleveId, sexe, lieuNaissance, etablissementPrecedent, photoNomFichier, adresse)
    {
        Id = id;
    }

    /// <summary>Modifie l'identité de l'élève (Prénom/Nom/Date de
    /// naissance/Sexe/Lieu de naissance/Établissement précédent/Photo/Adresse).
    /// Matricule et statut ne changent PAS ici — le matricule a sa propre
    /// action, <see cref="ChangerMatricule"/> (§221), et le statut a sa propre action dédiée, voir
    /// <see cref="ChangerStatut"/> (même distinction que
    /// Enseignant.Modifier/Desactiver/Activer). Lieu de naissance/
    /// Établissement précédent/Photo ajoutés le 2026-10-02 (RAPPORT.md
    /// §39.16) : capturés une seule fois à la création jusqu'alors, jamais
    /// corrigeables — même rigueur de bornes que le constructeur
    /// (dupliquée ici à dessein, pas seulement côté FluentValidation : voir
    /// le constructeur pour le même raisonnement de défense en
    /// profondeur).</summary>
    public void Modifier(
        string prenom, string nom, DateTime dateNaissance, string? sexe,
        string? lieuNaissance, string? etablissementPrecedent, string? photoNomFichier, string? adresse,
        DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(prenom))
            throw new DomainException("Le prénom de l'élève est obligatoire.");
        if (prenom.Length > 100)
            throw new DomainException("Le prénom de l'élève ne doit pas dépasser 100 caractères.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de l'élève est obligatoire.");
        if (nom.Length > 100)
            throw new DomainException("Le nom de l'élève ne doit pas dépasser 100 caractères.");
        if (sexe is { Length: > 10 })
            throw new DomainException("Le sexe de l'élève ne doit pas dépasser 10 caractères.");
        Garde.Longueur(lieuNaissance, 100, "Le lieu de naissance de l'élève");
        Garde.Longueur(etablissementPrecedent, 150, "L'établissement précédent de l'élève");
        Garde.Longueur(photoNomFichier, 260, "Le nom du fichier photo de l'élève");
        Garde.Longueur(adresse, LongueurAdresseMax, "L'adresse de l'élève");

        Prenom = prenom;
        Nom = nom;
        DateNaissance = DateTime.SpecifyKind(dateNaissance, DateTimeKind.Utc);
        Sexe = sexe;
        LieuNaissance = lieuNaissance;
        EtablissementPrecedent = etablissementPrecedent;
        PhotoNomFichier = photoNomFichier;
        Adresse = adresse;
        MarquerModifie(maintenant);
    }

    /// <summary>Corrige, ajoute ou retire le matricule (RAPPORT.md §221). L'unicité dans l'établissement est vérifiée par l'appelant
    /// (poste puis serveur à la synchronisation) : le Domaine ne lit pas la base. Tout le reste de l'élève est lié à son Id, rien ne se perd.</summary>
    public void ChangerMatricule(string? nouveau, DateTime maintenant)
    {
        NumeroMatricule = NormaliserMatricule(nouveau);
        MarquerModifie(maintenant);
    }

    /// <summary>Espaces autour retirés ; vide = pas de matricule ; 50 caractères au plus.</summary>
    public static string? NormaliserMatricule(string? matricule)
    {
        var propre = matricule?.Trim();
        if (string.IsNullOrEmpty(propre)) return null;
        if (propre.Length > 50)
            throw new DomainException("Le numéro matricule de l'élève ne doit pas dépasser 50 caractères.");
        return propre;
    }

    /// <summary><paramref name="compteCommeActif"/> vient de
    /// StatutEleve.CompteCommeActif du NOUVEAU statut (l'appelant le
    /// récupère avant d'appeler cette méthode — le Domaine ne va pas
    /// chercher le statut lui-même, il reste persistance-agnostique).
    /// Corrige un bug réel (RAPPORT.md §39) : avant cette méthode ne
    /// touchait jamais Actif, qui restait figé à true pour toujours quel
    /// que soit le nouveau statut.</summary>
    public void ChangerStatut(Guid nouveauStatutId, bool compteCommeActif, DateTime maintenant)
    {
        if (nouveauStatutId == Guid.Empty)
            throw new DomainException("Le nouveau statut de l'élève est obligatoire.");

        StatutEleveId = nouveauStatutId;
        Actif = compteCommeActif;
        MarquerModifie(maintenant);
    }
}
