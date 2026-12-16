using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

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
    /// <summary>Note de conduite donnée d'office à chaque élève (spec 2026-11-06) ; vide : la conduite se note par des évaluations.</summary>
    public decimal? NoteConduiteParDefaut { get; private set; }
    /// <summary>Coefficient de cette conduite dans la moyenne générale ; vide = 1.</summary>
    public decimal? CoefficientConduite { get; private set; }
    /// <summary>Organisation de l'emploi du temps (RAPPORT.md §163) : vrai = différent chaque semaine, faux = le même toute l'année,
    /// null = jamais choisi (l'écran déduit alors le mode des périodes saisies, comme avant ce réglage).</summary>
    public bool? EmploiDuTempsHebdomadaire { get; private set; }
    /// <summary>Numérotation automatique des matricules (RAPPORT.md §139). Faux par défaut : jusqu'au §139, « automatique » n'attribuait
    /// aucun numéro, la saisie restait manuelle.</summary>
    public bool GenerationMatriculeAutomatique { get; private set; }

    // Modèle du matricule automatique (RAPPORT.md §139) : voir ReglesMatricule.
    public string? MatriculePrefixe { get; private set; }
    public AnneeDansMatricule MatriculeAnnee { get; private set; }
    public int MatriculeChiffres { get; private set; } = 4;
    public int MatriculeNumeroDepart { get; private set; } = 1;
    public bool MatriculeRemiseAnnuelle { get; private set; }

    /// <summary>Vrai dès que le serveur a attribué une première plage de numéros : le retour à la saisie manuelle est alors interdit.
    /// Posé par le serveur seul, jamais poussable par un poste.</summary>
    public bool MatriculeAutomatiqueVerrouille { get; private set; }

    public FormatMatricule FormatMatricule =>
        new(MatriculePrefixe, MatriculeAnnee, MatriculeChiffres, MatriculeNumeroDepart, MatriculeRemiseAnnuelle);

    public bool EstSuspendu { get; private set; }
    public string? MotifSuspension { get; private set; }
    public DateTime? DateSuspension { get; private set; }

    // ---------- Pays et mentions officielles (RAPPORT.md §127.10) ----------
    // Copie de la fiche du pays : faite par le serveur seul (AppliquerPays), jamais poussable par un poste.
    public string? NomPays { get; private set; }
    public string? CouleursDrapeau { get; private set; }
    public string? RegionsPays { get; private set; }
    public string? LibelleDirectionRegionalePays { get; private set; }

    // Mentions officielles imprimées en tête des documents : préremplies d'après le pays, saisies et corrigées par l'école.
    public const int LongueurDirectionRegionale = 100;
    public string? IntituleEtat { get; private set; }
    public string? DeviseNationale { get; private set; }
    public string? MinistereGeneral { get; private set; }
    public string? MinistereProfessionnel { get; private set; }
    public string? DirectionRegionale { get; private set; }

    /// <summary>Teinte d'accent de la carte scolaire : une des <see cref="CouleursCarteScolaire.Toutes"/> (RAPPORT.md §127.6-B).</summary>
    public string CouleurCarte { get; private set; } = CouleursCarteScolaire.ParDefaut;

    /// <summary>Sur les cartes : la signature et le cachet numériques (vrai) ou la zone vide, signée et tamponnée à la main (faux, par défaut ;
    /// RAPPORT.md §127.5, lot 4). Sans image enregistrée, la zone vide s'impose d'elle-même.</summary>
    public bool SignatureNumeriqueCarte { get; private set; }

    /// <summary>Logo de l'école sur la carte scolaire : petit, en haut à gauche de l'en-tête (vrai), ou en filigrane très léger au centre (faux, par
    /// défaut ; RAPPORT.md §208). Sans logo, rien ne s'affiche.</summary>
    public bool LogoCarteEnTete { get; private set; }

    /// <summary>Clé secrète du code de contrôle des cartes (RAPPORT.md §127.7, lot 6), 32 octets en hexadécimal. Créée par le serveur, synchronisée vers
    /// les postes, jamais modifiable depuis un poste ni affichée. Null sur un poste qui ne l'a pas encore reçue.</summary>
    public string? CleVerificationCarte { get; private set; }

    /// <summary>Le code de l'école dans le lien de vérification des cartes (RAPPORT.md §231) : 4 signes sans 0, O, 1, I ni L, propre à chaque école
    /// (« …/C/B7Q4/K7M2QX9P »). Donné par le serveur à la création de l'école (ou au démarrage pour une école plus ancienne), synchronisé vers les
    /// postes, jamais modifiable depuis un poste : il est imprimé dans le QR de chaque carte. Null sur un poste qui ne l'a pas encore reçu.</summary>
    public string? CodeEcoleCarte { get; private set; }

    public IReadOnlyList<string> ListeRegionsPays => Pays.DecouperRegions(RegionsPays);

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
        CleVerificationCarte = CodeVerificationCarte.NouvelleCle();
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
        var regionRetenue = RegionDuPays(region);

        Nom = nom;
        Ville = ville;
        Region = regionRetenue;
        Telephone = telephone;
        Email = email;
        LogoUrl = logoUrl;
        NomSignataire = nomSignataire;
        FonctionSignataire = fonctionSignataire;
        NumeroAgrement = numeroAgrement;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Copie la fiche du pays de l'établissement (nom, couleurs, régions, sigle de la direction régionale). Avec
    /// <paramref name="initialiserMentions"/>, prérempli aussi les mentions officielles : à la création de l'établissement
    /// seulement, car ensuite elles appartiennent à l'école et une mise à jour de la fiche du pays ne doit pas les écraser.</summary>
    public void AppliquerPays(Pays pays, bool initialiserMentions, DateTime maintenant)
    {
        if (pays.Id != PaysId)
            throw new DomainException("Ce pays n'est pas celui de l'établissement.");

        NomPays = pays.Nom;
        CouleursDrapeau = pays.CouleursDrapeau;
        RegionsPays = pays.Regions;
        LibelleDirectionRegionalePays = pays.LibelleDirectionRegionale;

        if (initialiserMentions)
        {
            IntituleEtat = pays.IntituleEtat;
            DeviseNationale = pays.DeviseNationale;
            MinistereGeneral = pays.MinistereEducation;
            MinistereProfessionnel = pays.MinistereEnseignementProfessionnel;
            DirectionRegionale = ProposerDirectionRegionale(pays.LibelleDirectionRegionale, Region);
        }

        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Enregistre les mentions officielles saisies par l'école. L'intitulé de l'État est obligatoire : il ouvre l'en-tête
    /// de tous les documents officiels.</summary>
    public void ModifierMentionsOfficielles(string? intituleEtat, string? deviseNationale, string? ministereGeneral,
        string? ministereProfessionnel, string? directionRegionale, DateTime maintenant)
    {
        if (string.IsNullOrWhiteSpace(intituleEtat))
            throw new DomainException("L'intitulé officiel de l'État est obligatoire (ex. « République du Niger ») : il figure en tête des documents officiels.");

        var intitule = intituleEtat.Trim();
        var devise = Rogner(deviseNationale);
        var ministere = Rogner(ministereGeneral);
        var ministerePro = Rogner(ministereProfessionnel);
        var direction = Rogner(directionRegionale);
        Garde.Longueur(intitule, Pays.LongueurIntituleEtat, "L'intitulé officiel de l'État");
        Garde.Longueur(devise, Pays.LongueurDeviseNationale, "La devise nationale");
        Garde.Longueur(ministere, Pays.LongueurMinistere, "Le ministère de l'enseignement général");
        Garde.Longueur(ministerePro, Pays.LongueurMinistere, "Le ministère de l'enseignement professionnel");
        Garde.Longueur(direction, LongueurDirectionRegionale, "La direction régionale");

        IntituleEtat = intitule;
        DeviseNationale = devise;
        MinistereGeneral = ministere;
        MinistereProfessionnel = ministerePro;
        DirectionRegionale = direction;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Donne une clé de vérification des cartes à un établissement créé avant le lot 6 (RAPPORT.md §127.7) ; ne remplace jamais une clé
    /// existante, sans quoi toutes les cartes déjà imprimées deviendraient « fausses ». Rend vrai si une clé a été attribuée.</summary>
    public bool AttribuerCleVerificationCarte(DateTime maintenant)
    {
        if (!string.IsNullOrEmpty(CleVerificationCarte)) return false;
        CleVerificationCarte = CodeVerificationCarte.NouvelleCle();
        Version++;
        MarquerModifie(maintenant);
        return true;
    }

    /// <summary>Donne son code de lien à une école qui n'en a pas (le serveur l'a vérifié libre) ; ne remplace jamais un code existant, imprimé dans
    /// le QR des cartes déjà distribuées. Rend vrai si le code a été attribué.</summary>
    public bool AttribuerCodeEcoleCarte(string code, DateTime maintenant)
    {
        if (!string.IsNullOrEmpty(CodeEcoleCarte)) return false;
        if (!CodeVerificationCarte.EstCode(code, CodeVerificationCarte.LongueurCodeEcole))
            throw new DomainException("Le code d'une école compte 4 signes, sans 0, O, 1, I ni L.");
        CodeEcoleCarte = code;
        Version++;
        MarquerModifie(maintenant);
        return true;
    }

    /// <summary>Signature et cachet numériques sur les cartes, ou zone vide à signer et tamponner à la main.</summary>
    public void ModifierSignatureNumeriqueCarte(bool numerique, DateTime maintenant)
    {
        SignatureNumeriqueCarte = numerique;
        Version++;
        MarquerModifie(maintenant);
    }

    public void ModifierLogoCarteEnTete(bool enTete, DateTime maintenant)
    {
        if (LogoCarteEnTete == enTete) return;
        LogoCarteEnTete = enTete;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Choisit la teinte de la carte scolaire : une des six, ou une couleur libre « #RRGGBB » ; sans valeur, la carte redevient verte.</summary>
    public void ModifierCouleurCarte(string? couleur, DateTime maintenant)
    {
        var code = string.IsNullOrWhiteSpace(couleur) ? CouleursCarteScolaire.ParDefaut : CouleursCarteScolaire.Reconnaitre(couleur)
            ?? throw new DomainException(CouleursCarteScolaire.MessageInvalide);

        CouleurCarte = code;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>« D.R.E.S / Maradi » d'après le sigle du pays et la région ; le sigle seul sans région ; rien sans sigle.</summary>
    public static string? ProposerDirectionRegionale(string? libelle, string? region)
    {
        if (string.IsNullOrWhiteSpace(libelle))
            return null;

        return string.IsNullOrWhiteSpace(region) ? libelle.Trim() : $"{libelle.Trim()} / {region.Trim()}";
    }

    private static string? Rogner(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();

    /// <summary>La liste des régions du pays n'est qu'une suggestion (RAPPORT.md §127.10, validé) : une région qui y figure prend
    /// l'orthographe de la liste (elle compose la direction régionale des documents), une autre est gardée telle quelle.</summary>
    private string? RegionDuPays(string? region)
    {
        var regions = ListeRegionsPays;
        if (string.IsNullOrWhiteSpace(region) || regions.Count == 0)
            return region;

        var saisie = region.Trim();
        return regions.FirstOrDefault(r => string.Equals(r, saisie, StringComparison.CurrentCultureIgnoreCase)) ?? saisie;
    }

    public void ModifierParametresAcademiques(
        decimal seuilMoyennePassage, int delaiJustificationAbsenceJours, int capaciteMaxClasse,
        bool blocageBulletinSiImpaye, bool generationMatriculeAutomatique, DateTime maintenant, decimal? noteConduiteParDefaut = null,
        decimal? coefficientConduite = null)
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
        if (!generationMatriculeAutomatique && MatriculeAutomatiqueVerrouille)
            throw new DomainException(ReglesMatricule.MessageRetourManuelInterdit);
        ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(noteConduiteParDefaut).LeverSiInvalide();
        ReglesParametresAcademiques.ValiderCoefficientConduite(coefficientConduite).LeverSiInvalide();

        SeuilMoyennePassage = seuilMoyennePassage;
        DelaiJustificationAbsenceJours = delaiJustificationAbsenceJours;
        CapaciteMaxClasse = capaciteMaxClasse;
        BlocageBulletinSiImpaye = blocageBulletinSiImpaye;
        GenerationMatriculeAutomatique = generationMatriculeAutomatique;
        NoteConduiteParDefaut = noteConduiteParDefaut;
        CoefficientConduite = coefficientConduite;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Mode et modèle des matricules (RAPPORT.md §139). Le modèle peut changer à tout moment : il ne vaut que pour les élèves suivants,
    /// un matricule attribué ne change jamais.</summary>
    public void DefinirNumerotationMatricule(bool automatique, FormatMatricule format, DateTime maintenant)
    {
        if (!automatique && MatriculeAutomatiqueVerrouille)
            throw new DomainException(ReglesMatricule.MessageRetourManuelInterdit);

        var validation = ReglesMatricule.Valider(format);
        if (!validation.EstValide)
            throw new DomainException(validation.Erreurs[0].Message);

        GenerationMatriculeAutomatique = automatique;
        MatriculePrefixe = ReglesMatricule.NormaliserPrefixe(format.Prefixe);
        MatriculeAnnee = format.Annee;
        MatriculeChiffres = format.Chiffres;
        MatriculeNumeroDepart = format.NumeroDepart;
        MatriculeRemiseAnnuelle = format.RemiseAnnuelle;
        Version++;
        MarquerModifie(maintenant);
    }

    /// <summary>Choisit l'organisation de l'emploi du temps pour toute l'école. Aucun cours ni aucune semaine n'est supprimé :
    /// seul l'affichage change. Renvoie faux si rien ne change.</summary>
    public bool DefinirOrganisationEmploiDuTemps(bool hebdomadaire, DateTime maintenant)
    {
        if (EmploiDuTempsHebdomadaire == hebdomadaire) return false;
        EmploiDuTempsHebdomadaire = hebdomadaire;
        MarquerModifie(maintenant);
        return true;
    }

    /// <summary>Appelé par le serveur à la première plage de numéros attribuée. Renvoie faux si c'était déjà fait.</summary>
    public bool VerrouillerMatriculeAutomatique(DateTime maintenant)
    {
        if (MatriculeAutomatiqueVerrouille) return false;
        MatriculeAutomatiqueVerrouille = true;
        MarquerModifie(maintenant);
        return true;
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
