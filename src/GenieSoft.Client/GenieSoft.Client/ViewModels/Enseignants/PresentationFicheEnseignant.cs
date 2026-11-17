using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Enseignants;

// Modèles d'AFFICHAGE de la Fiche Enseignant et du Tableau de bord enseignant (RAPPORT.md §108) : tout est déjà mis en forme (« 3ème A », « 18 h par semaine », « 32 élèves »).
// Les écrans ne font aucun calcul. Les alertes réutilisent AlerteFiche (Fiche Élève) : même présentation, mêmes teintes.

/// <summary>Index des onglets de la fiche (cibles des liens des alertes).</summary>
public static class OngletsFicheEnseignant
{
    public const int VueEnsemble = 0;
    public const int Documents = 1;
}

/// <summary>Une affectation de l'année en cours : « 3ème A · Mathématiques », avec salle, effectif et heures.</summary>
public sealed record AffectationLigne(string Classe, string Matiere, string Detail, bool EstTitulaire)
{
    public bool ADuDetail => !string.IsNullOrWhiteSpace(Detail);
}

/// <summary>Une année passée dans l'historique : l'année et ce que l'enseignant y a enseigné. <see cref="EstDerniere"/> sert à ne pas tracer de trait sous la dernière.</summary>
public sealed record AnneeHistoriqueLigne(string Titre, string Detail, bool EstActuelle, bool EstDerniere);

/// <summary>Classes et charge horaire de l'enseignant pour l'année en cours, et ses années précédentes.</summary>
public sealed record ClassesAffichage(
    string AnneeLibelle, bool AUneAnneeEnCours, IReadOnlyList<AffectationLigne> Lignes, string Resume, string Charge, IReadOnlyList<AnneeHistoriqueLigne> Historique)
{
    public bool ALignes => Lignes.Count > 0;
    public bool AUnHistorique => Historique.Count > 0;
}

/// <summary>Un cours du jour avec son état par rapport à l'heure qu'il est.</summary>
public sealed record CoursLigne(string Heure, string Classe, string Matiere, string Salle, bool EstEnCours, bool EstProchain, bool EstTermine)
{
    public bool ASalle => !string.IsNullOrWhiteSpace(Salle);
    public bool ADeEtat => EstEnCours || EstProchain || EstTermine;
    public string EtatLibelle => EstEnCours ? "En cours" : EstProchain ? "Prochain" : EstTermine ? "Terminé" : string.Empty;
}

/// <summary>Emploi du temps du jour (cours triés par heure) et résumé de la semaine.</summary>
public sealed record PlanningAffichage(string Jour, string Resume, string Semaine, IReadOnlyList<CoursLigne> Cours)
{
    public bool ADesCours => Cours.Count > 0;
}

/// <summary>Une carte de la liste de contrôle des documents : Diplôme, Contrat de travail… avec son état.</summary>
public sealed record DocumentCarte(string Code, string Libelle, bool Fourni, string Etat, string? NomFichier, string? Taille, string? DateDepot, Guid? DocumentId)
{
    public bool EstManquant => !Fourni;
    public bool ADesDetails => Fourni;
    public string ActionLibelle => Fourni ? "Remplacer" : "Déposer";
}

/// <summary>Documents de l'enseignant mis en forme : une carte par type, résumé « 1 sur 2 documents fournis ».</summary>
public sealed record DocumentsAffichage(IReadOnlyList<DocumentCarte> Cartes, string Resume, int Manquants)
{
    public bool AManquants => Manquants > 0;
}

/// <summary>Une classe du tableau de bord, regroupant les matières enseignées dedans.</summary>
public sealed record ClasseTableauLigne(Guid ClasseId, string Nom, string Matieres, int Effectif, string EffectifAffiche, string SalleAffichee, bool EstTitulaire);

/// <summary>Un élément de « Attention requise » du tableau de bord. <see cref="Action"/> vaut « presences » ou « notes » (écran à ouvrir), null s'il n'y a rien à ouvrir.</summary>
public sealed record ItemAttention(string Gravite, string Titre, string Detail, string? ActionLibelle, string? Action)
{
    public bool EstDanger => Gravite == "danger";
    public bool EstAvertissement => Gravite == "warn";
    public bool EstInfo => Gravite == "info";
    public bool AUneAction => Action is not null;
}

/// <summary>Règles d'affichage et de calcul de la Fiche Enseignant et de son tableau de bord, SANS base ni écran : chaque règle se teste seule.</summary>
public static class PresentationFicheEnseignant
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public const string NonRenseigne = "Non renseigné";

    private static readonly (string Code, string Libelle)[] TypesDocuments =
    [
        ("diplome", "Diplôme"),
        ("contrat_travail", "Contrat de travail"),
    ];

    // ---------- Formats ----------

    private static string Pluriel(int n, string singulier, string pluriel) => n > 1 ? pluriel : singulier;

    public static string DateLongue(DateTime date) => date.ToString("d MMMM yyyy", Fr);

    /// <summary>« 18 », « 4,5 » : deux décimales au plus, sans zéros inutiles.</summary>
    public static string Nombre(decimal valeur) => valeur.ToString("0.##", Fr);

    public static string Initiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Texte d'un champ facultatif : « Non renseigné » plutôt qu'une cellule blanche ou un tiret.</summary>
    public static string Valeur(string? texte) => string.IsNullOrWhiteSpace(texte) ? NonRenseigne : texte.Trim();

    public static bool EstRenseigne(string? texte) => !string.IsNullOrWhiteSpace(texte);

    /// <summary>« Moins d'un an », « 1 an », « 14 ans » ; non renseigné si l'école ne l'a pas saisi.</summary>
    public static string Experience(int? annees) => annees switch
    {
        null => NonRenseigne,
        0 => "Moins d'un an",
        1 => "1 an",
        _ => $"{annees} ans",
    };

    /// <summary>« 150 000 FCFA par mois », « 2 000 FCFA de l'heure », ou « Aucun salaire prévu » (spec 2026-11-03).</summary>
    public static string Remuneration(Services.RemunerationApiDto? remuneration) => remuneration switch
    {
        null => "Aucun salaire prévu",
        { Mode: GenieSoft.Domain.Enums.ModeRemuneration.Horaire } r => $"{Eleves.PresentationFicheEleve.FormaterFcfa(r.Montant)} FCFA de l'heure",
        { } r => $"{Eleves.PresentationFicheEleve.FormaterFcfa(r.Montant)} FCFA par mois",
    };

    public static string EffectifTexte(int n) => n switch
    {
        <= 0 => "Aucun élève",
        1 => "1 élève",
        _ => $"{n} élèves",
    };

    public static string DossierCreeLe(DateTime dateCreation) =>
        dateCreation == default ? "Date de création inconnue" : $"Dossier créé le {DateLongue(dateCreation)}";

    // ---------- Année de référence ----------

    /// <summary>L'année qui contient <paramref name="aujourdHui"/> (la plus récente si plusieurs se chevauchent) ; null s'il n'y en a aucune.</summary>
    public static AnneeFiche? AnneeEnCours(IReadOnlyList<AnneeFiche> annees, DateTime aujourdHui) =>
        annees.Where(a => a.EstEnCoursLe(aujourdHui)).OrderByDescending(a => a.Debut).FirstOrDefault();

    // ---------- Classes et charge ----------

    /// <summary>« Salle 4 » pour « 4 », mais « Salle 4 » tel quel (jamais « Salle Salle 4 ») ; vide si absente.</summary>
    public static string LibelleSalle(string? salle)
    {
        if (string.IsNullOrWhiteSpace(salle))
        {
            return string.Empty;
        }

        var s = salle.Trim();
        return s.StartsWith("Salle", StringComparison.CurrentCultureIgnoreCase) ? s : $"Salle {s}";
    }

    private static string DetailAffectation(AffectationFiche a)
    {
        var morceaux = new List<string>();
        if (!string.IsNullOrWhiteSpace(a.Salle))
        {
            morceaux.Add(LibelleSalle(a.Salle));
        }

        morceaux.Add(EffectifTexte(a.Effectif));
        if (a.HeuresParSemaine is { } h && h > 0)
        {
            morceaux.Add($"{Nombre(h)} h/semaine");
        }

        return string.Join(" · ", morceaux);
    }

    public static ClassesAffichage Classes(IReadOnlyList<AffectationFiche> affectations, IReadOnlyList<AnneeFiche> annees, DateTime aujourdHui)
    {
        var courante = AnneeEnCours(annees, aujourdHui);
        var duJour = courante is null ? [] : affectations.Where(a => a.AnneeId == courante.Id).ToList();

        var lignes = duJour
            .OrderByDescending(a => a.ProfesseurPrincipal)
            .ThenBy(a => a.Classe, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(a => a.Matiere, StringComparer.CurrentCultureIgnoreCase)
            .Select(a => new AffectationLigne(a.Classe, a.Matiere, DetailAffectation(a), a.ProfesseurPrincipal))
            .ToList();

        var nombreClasses = duJour.Select(a => a.ClasseId).Distinct().Count();
        var nombreMatieres = duJour.Select(a => a.MatiereId).Distinct().Count();
        var resume = duJour.Count == 0
            ? "Aucune classe affectée"
            : $"{nombreClasses} {Pluriel(nombreClasses, "classe", "classes")} · {nombreMatieres} {Pluriel(nombreMatieres, "matière", "matières")}";

        var heures = duJour.Where(a => a.HeuresParSemaine is > 0).Sum(a => a.HeuresParSemaine!.Value);
        var charge = heures > 0 ? $"{Nombre(heures)} h par semaine" : "Non renseignée";

        var autres = affectations
            .Where(a => courante is null || a.AnneeId != courante.Id)
            .GroupBy(a => a.AnneeId)
            .OrderByDescending(g => g.First().AnneeDebut)
            .Select(g => (Annee: g.First().Annee, Detail: string.Join(" · ", g
                .GroupBy(a => a.ClasseId)
                .OrderBy(c => c.First().Classe, StringComparer.CurrentCultureIgnoreCase)
                .Select(c => $"{c.First().Classe} ({string.Join(", ", c.Select(a => a.Matiere).Distinct(StringComparer.CurrentCultureIgnoreCase))})"))))
            .ToList();

        var historique = new List<AnneeHistoriqueLigne>();
        if (courante is not null && duJour.Count > 0)
        {
            historique.Add(new AnneeHistoriqueLigne(courante.Libelle, "Année en cours", true, autres.Count == 0));
        }

        for (var i = 0; i < autres.Count; i++)
        {
            historique.Add(new AnneeHistoriqueLigne(autres[i].Annee, autres[i].Detail, false, i == autres.Count - 1));
        }

        return new ClassesAffichage(
            courante?.Libelle ?? "Aucune année en cours", courante is not null, lignes, resume, charge, historique);
    }

    // ---------- Emploi du temps du jour ----------

    private static int JourSemaineIso(DateTime date) => date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;

    public static PlanningAffichage Planning(IReadOnlyList<CreneauFiche> creneaux, DateTime maintenant)
    {
        var jour = JourSemaineIso(maintenant);
        var libelleJour = maintenant.ToString("dddd", Fr);
        var heure = maintenant.TimeOfDay;

        var duJour = creneaux.Where(c => c.JourSemaine == jour).OrderBy(c => c.Debut).ToList();
        var prochain = duJour.FirstOrDefault(c => c.Debut > heure);

        var cours = duJour.Select(c => new CoursLigne(
            $"{c.Debut:hh\\hmm} – {c.Fin:hh\\hmm}", c.Classe, c.Matiere, LibelleSalle(c.Salle),
            c.Debut <= heure && heure < c.Fin, ReferenceEquals(c, prochain), c.Fin <= heure)).ToList();

        string resume;
        if (duJour.Count == 0)
        {
            resume = creneaux.Count == 0 ? "Aucun cours dans l'emploi du temps." : $"Aucun cours ce {libelleJour}.";
        }
        else
        {
            resume = $"{duJour.Count} {Pluriel(duJour.Count, "cours", "cours")} aujourd'hui";
            if (prochain is not null)
            {
                resume += $" · prochain à {prochain.Debut:hh\\hmm}";
            }
            else if (!cours.Any(c => c.EstEnCours))
            {
                resume += " · journée terminée";
            }
        }

        var semaine = creneaux.Count == 0
            ? "Aucun créneau cette année."
            : $"{creneaux.Count} {Pluriel(creneaux.Count, "créneau", "créneaux")} par semaine";

        return new PlanningAffichage($"Aujourd'hui · {libelleJour}", resume, semaine, cours);
    }

    /// <summary>Emploi du temps d'une année qui n'est PAS l'année en cours : « les cours d'aujourd'hui » n'aurait aucun sens (jamais les créneaux d'une autre année présentés comme ceux du jour).</summary>
    public static PlanningAffichage PlanningAutreAnnee(string anneeLibelle, IReadOnlyList<CreneauFiche> creneaux) =>
        new($"Année {anneeLibelle}", "Le détail du jour n'est affiché que pour l'année en cours.",
            creneaux.Count == 0 ? "Aucun créneau cette année-là." : $"{creneaux.Count} {Pluriel(creneaux.Count, "créneau", "créneaux")} par semaine", []);

    // ---------- Documents ----------

    private static string Taille(int octets) => octets switch
    {
        < 1024 => $"{octets} o",
        < 1024 * 1024 => $"{octets / 1024.0:0.#} Ko".Replace('.', ','),
        _ => $"{octets / (1024.0 * 1024.0):0.#} Mo".Replace('.', ','),
    };

    private static string LibelleType(string code)
    {
        var connu = TypesDocuments.FirstOrDefault(t => t.Code == code);
        if (connu.Code is not null)
        {
            return connu.Libelle;
        }

        var texte = code.Replace('_', ' ').Trim();
        return texte.Length == 0 ? "Autre document" : char.ToUpper(texte[0], Fr) + texte[1..];
    }

    public static DocumentsAffichage Documents(IReadOnlyList<DocumentEnseignantApiDto> documents)
    {
        var cartes = new List<DocumentCarte>();
        foreach (var (code, libelle) in TypesDocuments)
        {
            var d = documents.Where(x => x.Type == code).OrderByDescending(x => x.DateCreation).FirstOrDefault();
            cartes.Add(CarteDe(code, libelle, d));
        }

        // Types inconnus déposés par ailleurs : jamais cachés.
        foreach (var d in documents.Where(x => TypesDocuments.All(t => t.Code != x.Type)).GroupBy(x => x.Type).Select(g => g.OrderByDescending(x => x.DateCreation).First()))
        {
            cartes.Add(CarteDe(d.Type, LibelleType(d.Type), d));
        }

        var fournis = cartes.Count(c => c.Fourni);
        var manquants = cartes.Count - fournis;
        var resume = $"{fournis} sur {cartes.Count} {Pluriel(cartes.Count, "document fourni", "documents fournis")}";
        return new DocumentsAffichage(cartes, resume, manquants);
    }

    private static DocumentCarte CarteDe(string code, string libelle, DocumentEnseignantApiDto? d)
    {
        if (d is null)
        {
            return new DocumentCarte(code, libelle, false, "Manquant", null, null, null, null);
        }

        var date = d.DateCreation.Kind == DateTimeKind.Utc ? d.DateCreation.ToLocalTime() : d.DateCreation;
        return new DocumentCarte(code, libelle, true, $"Fourni le {DateLongue(date)}", d.NomFichier, Taille(d.TailleOctets), DateLongue(date), d.Id);
    }

    // ---------- Alertes de la fiche ----------

    /// <summary>Alertes calculées à partir de ce qui a été LU : une donnée illisible ne produit jamais d'alerte (ni fausse réassurance). <paramref name="documents"/> et
    /// <paramref name="signaux"/> sont null quand leur lecture a échoué ; <paramref name="classes"/> aussi.</summary>
    public static IReadOnlyList<AlerteFiche> Alertes(
        IdentiteEnseignant identite, ClassesAffichage? classes, DocumentsAffichage? documents, SignauxEnseignant? signaux)
    {
        var alertes = new List<AlerteFiche>();

        if (!identite.Actif)
        {
            alertes.Add(new AlerteFiche("info", "Dossier archivé", "Cet enseignant n'est plus proposé pour de nouvelles affectations, ni dans les emplois du temps et les stages.", null));
            if (signaux is { } s && (s.ClassesTitulaire > 0 || s.Creneaux > 0))
            {
                var morceaux = new List<string>();
                if (s.ClassesTitulaire > 0)
                {
                    morceaux.Add($"titulaire de {s.ClassesTitulaire} {Pluriel(s.ClassesTitulaire, "classe", "classes")}");
                }

                if (s.Creneaux > 0)
                {
                    morceaux.Add($"{s.Creneaux} {Pluriel(s.Creneaux, "créneau", "créneaux")} d'emploi du temps");
                }

                alertes.Add(new AlerteFiche("warn", "Archivé mais encore affecté", $"Encore {string.Join(" et ", morceaux)} : pensez à les réaffecter.", null));
            }
        }

        if (signaux is { } sg && sg.NombreAbsencesEnAttente > 0)
        {
            var n = sg.NombreAbsencesEnAttente;
            alertes.Add(new AlerteFiche(
                "danger",
                $"{n} {Pluriel(n, "absence ou retard en attente", "absences ou retards en attente")} de justification",
                $"Classes concernées : {string.Join(" · ", sg.AbsencesEnAttente.Select(a => a.Classe))}.", null));
        }

        if (identite.Actif && classes is { AUneAnneeEnCours: true, ALignes: false })
        {
            alertes.Add(new AlerteFiche("warn", $"Aucune classe pour {classes.AnneeLibelle}", "Cet enseignant est actif mais n'a aucune affectation cette année.", null));
        }

        if (documents is { } docs)
        {
            foreach (var carte in docs.Cartes.Where(c => c.EstManquant))
            {
                alertes.Add(new AlerteFiche("warn", $"{carte.Libelle} non déposé", "Déposez-le dans l'onglet Documents.", OngletsFicheEnseignant.Documents));
            }
        }

        if (signaux is { EvaluationsEnBrouillon: > 0 } brouillons)
        {
            var n = brouillons.EvaluationsEnBrouillon;
            alertes.Add(new AlerteFiche("info", $"{n} {Pluriel(n, "évaluation en brouillon", "évaluations en brouillon")}", "À terminer dans Notes et bulletins.", null));
        }

        if (!EstRenseigne(identite.Telephone))
        {
            alertes.Add(new AlerteFiche("info", "Aucun numéro de téléphone", "Renseignez-le avec « Modifier » pour pouvoir joindre l'enseignant.", null));
        }

        if (!EstRenseigne(identite.Email))
        {
            alertes.Add(new AlerteFiche("info", "Aucune adresse email", "Renseignez-la avec « Modifier » pour pouvoir écrire à l'enseignant.", null));
        }

        var ordre = new Dictionary<string, int> { ["danger"] = 0, ["warn"] = 1, ["info"] = 2 };
        return alertes.OrderBy(a => ordre.GetValueOrDefault(a.Gravite, 3)).ToList();
    }

    // ---------- Archivage ----------

    /// <summary>Ce que l'archivage laisse en l'état et que l'utilisateur doit connaître AVANT de confirmer. Jamais bloquant : l'archivage est réversible.</summary>
    public static IReadOnlyList<string> ConstatsArchivage(SignauxEnseignant? signaux, string? anneeLibelle)
    {
        var constats = new List<string>();
        if (signaux is null)
        {
            return constats;
        }

        var annee = string.IsNullOrWhiteSpace(anneeLibelle) ? string.Empty : $" ({anneeLibelle})";
        if (signaux.ClassesTitulaire > 0)
        {
            constats.Add($"Titulaire de {signaux.ClassesTitulaire} {Pluriel(signaux.ClassesTitulaire, "classe", "classes")}{annee} : pensez à désigner un autre titulaire.");
        }

        if (signaux.Creneaux > 0)
        {
            constats.Add($"{signaux.Creneaux} {Pluriel(signaux.Creneaux, "créneau", "créneaux")} dans l'emploi du temps{annee} : ils restent à réaffecter.");
        }

        if (signaux.EvaluationsEnBrouillon > 0)
        {
            var n = signaux.EvaluationsEnBrouillon;
            constats.Add($"{n} {Pluriel(n, "évaluation en brouillon", "évaluations en brouillon")}{annee} : elles ne seront pas supprimées.");
        }

        if (signaux.NombreAbsencesEnAttente > 0)
        {
            var n = signaux.NombreAbsencesEnAttente;
            constats.Add($"{n} {Pluriel(n, "absence ou retard en attente", "absences ou retards en attente")} de justification dans ses classes.");
        }

        return constats;
    }

    // ---------- Tableau de bord ----------

    public static IReadOnlyList<ClasseTableauLigne> ClassesTableau(IReadOnlyList<AffectationFiche> affectations) =>
        affectations
            .GroupBy(a => a.ClasseId)
            .Select(g =>
            {
                var premiere = g.First();
                var matieres = string.Join(", ", g.Select(a => a.Matiere).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(m => m, StringComparer.CurrentCultureIgnoreCase));
                var salle = string.IsNullOrWhiteSpace(premiere.Salle) ? string.Empty : $" · {LibelleSalle(premiere.Salle)}";
                return new ClasseTableauLigne(
                    g.Key, premiere.Classe, matieres, premiere.Effectif, EffectifTexte(premiere.Effectif), salle, g.Any(a => a.ProfesseurPrincipal));
            })
            .OrderByDescending(c => c.EstTitulaire)
            .ThenBy(c => c.Nom, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public static string ClassesResume(IReadOnlyList<ClasseTableauLigne> classes) =>
        classes.Count == 0 ? "—" : string.Join(" · ", classes.Select(c => c.Nom));

    public static string ElevesSuivisDetail(IReadOnlyList<ClasseTableauLigne> classes) =>
        classes.Count == 0 ? "—" : string.Join(" · ", classes.Select(c => $"{c.Effectif} en {c.Nom}"));

    /// <summary>Éléments de « Attention requise » : seulement ce qui existe (jamais « 0 évaluation(s) »). Vide = tout est à jour.</summary>
    public static IReadOnlyList<ItemAttention> Attention(SignauxEnseignant? signaux, int delaiJustificationJours)
    {
        var items = new List<ItemAttention>();
        if (signaux is null)
        {
            return items;
        }

        if (signaux.NombreAbsencesEnAttente > 0)
        {
            var n = signaux.NombreAbsencesEnAttente;
            items.Add(new ItemAttention(
                "danger",
                $"{n} {Pluriel(n, "absence ou retard en attente", "absences ou retards en attente")} de justification",
                $"{string.Join(" · ", signaux.AbsencesEnAttente.Select(a => $"{a.Classe} ({a.Nombre})"))} · délai de justification : {delaiJustificationJours} {Pluriel(delaiJustificationJours, "jour", "jours")}",
                "Traiter", "presences"));
        }

        if (signaux.EvaluationsEnBrouillon > 0)
        {
            var n = signaux.EvaluationsEnBrouillon;
            items.Add(new ItemAttention("info", $"{n} {Pluriel(n, "évaluation encore en brouillon", "évaluations encore en brouillon")}", "À terminer dans Notes et bulletins.", "Saisir", "notes"));
        }

        return items;
    }
}
