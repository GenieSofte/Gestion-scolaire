using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.JournalAudit;

/// <summary>Traduit ce que le journal d'audit STOCKE (codes techniques) en ce que l'utilisateur LIT (RAPPORT.md §102, lot 1C). Jusqu'ici l'écran et l'encart « Activité récente »
/// du Tableau de bord affichaient les codes bruts (« changement_mot_de_passe », « etablissement », « GrilleTarifaire »), tous les badges étaient gris, et la colonne « Détail »
/// montrait le type d'entité technique au lieu du détail. Un seul dictionnaire, partagé par les deux écrans et par la recherche (qui traduit le terme saisi en codes).
/// Un code inconnu n'est jamais perdu : il est humanisé (« mot_de_passe » → « Mot de passe »).</summary>
public static class LibellesAudit
{
    private static readonly IReadOnlyDictionary<string, (string Libelle, VarianteBadgeAudit Variante)> Actions =
        new Dictionary<string, (string, VarianteBadgeAudit)>(StringComparer.Ordinal)
        {
            ["connexion"] = ("Connexion", VarianteBadgeAudit.Info),
            ["echec_connexion"] = ("Échec de connexion", VarianteBadgeAudit.Warn),
            ["tentative_compte_verrouille"] = ("Tentative sur un compte verrouillé", VarianteBadgeAudit.Warn),
            ["transmission_administration_principale"] = ("Transmission de l'administration principale", VarianteBadgeAudit.Warn),
            ["export"] = ("Export de liste", VarianteBadgeAudit.Info),
            ["creation"] = ("Création", VarianteBadgeAudit.Success),
            ["modification"] = ("Modification", VarianteBadgeAudit.Info),
            ["archivage"] = ("Archivage", VarianteBadgeAudit.Warn),
            ["annulation"] = ("Annulation", VarianteBadgeAudit.Warn),
            ["restauration"] = ("Restauration", VarianteBadgeAudit.Success),
            ["changement_mot_de_passe"] = ("Mot de passe changé", VarianteBadgeAudit.Info),
            ["reinitialisation_mot_de_passe"] = ("Mot de passe réinitialisé", VarianteBadgeAudit.Warn),
            ["generation_codes_secours"] = ("Codes de secours générés", VarianteBadgeAudit.Info),
            ["recuperation_code_secours"] = ("Compte récupéré par code de secours", VarianteBadgeAudit.Warn),
            ["reinitialisation_par_support"] = ("Mot de passe réinitialisé par le support GénieSchool", VarianteBadgeAudit.Warn),
            ["acceptation_conditions"] = ("Conditions d'utilisation acceptées", VarianteBadgeAudit.Info),
            ["activation_compte"] = ("Compte activé", VarianteBadgeAudit.Success),
            ["desactivation_compte"] = ("Compte désactivé", VarianteBadgeAudit.Warn),
            ["changement_role"] = ("Rôle modifié", VarianteBadgeAudit.Info),
            ["activation_cycle"] = ("Cycle activé", VarianteBadgeAudit.Info),
            ["activation_type_enseignement"] = ("Type d'enseignement activé", VarianteBadgeAudit.Info),
            ["definition_numero_agrement"] = ("Numéro d'agrément défini", VarianteBadgeAudit.Info),
            ["soumission"] = ("Soumission", VarianteBadgeAudit.Info),
            ["validation"] = ("Validation", VarianteBadgeAudit.Success),
            ["reouverture"] = ("Réouverture pour correction", VarianteBadgeAudit.Warn),
            ["reouverture_refusee"] = ("Mot de passe refusé (note officielle)", VarianteBadgeAudit.Danger),
            ["transmission"] = ("Transmission", VarianteBadgeAudit.Info),
            ["convocation"] = ("Convocation", VarianteBadgeAudit.Info),
            ["enregistrement_resultat"] = ("Résultat enregistré", VarianteBadgeAudit.Success),
            ["ajout_candidats"] = ("Candidats ajoutés", VarianteBadgeAudit.Info),
            ["reimpression"] = ("Carte réimprimée", VarianteBadgeAudit.Info),
            ["depot_visuel_officiel"] = ("Signature ou cachet déposé", VarianteBadgeAudit.Warn),
            ["remplacement_visuel_officiel"] = ("Signature ou cachet remplacé", VarianteBadgeAudit.Warn),
            ["retrait_visuel_officiel"] = ("Signature ou cachet retiré", VarianteBadgeAudit.Warn),
            ["depassement_capacite"] = ("Classe complète dépassée", VarianteBadgeAudit.Warn),
            ["justification_hors_delai"] = ("Absence justifiée hors délai", VarianteBadgeAudit.Warn),
            ["facturation_automatique"] = ("Frais facturés automatiquement", VarianteBadgeAudit.Info),
            ["impression_recu"] = ("Reçu imprimé", VarianteBadgeAudit.Neutral),
            ["renvoi_quarantaine"] = ("Saisies renvoyées au serveur", VarianteBadgeAudit.Info),
            ["generation_bulletins_incomplete"] = ("Bulletins générés, classe incomplète", VarianteBadgeAudit.Warn),
        };

    private static readonly IReadOnlyDictionary<string, string> Modules =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["paiement"] = "Paiements",
            ["recu"] = "Reçus",
            ["depense"] = "Dépenses",
            ["utilisateur"] = "Utilisateurs",
            ["etablissement"] = "Établissement",
            ["academique"] = "Académique",
            ["frais"] = "Frais de scolarité",
            ["eleve"] = "Élèves",
            ["enseignant"] = "Enseignants",
            ["notes"] = "Notes",
            ["emploi_du_temps"] = "Emploi du temps",
            ["examen"] = "Examens",
        };

    private static readonly IReadOnlyDictionary<string, string> Entites =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Utilisateur"] = "Compte utilisateur",
            ["TypeFrais"] = "Type de frais",
            ["PeriodeFrais"] = "Période de frais",
            ["GrilleTarifaire"] = "Tarif",
            ["AnneeScolaire"] = "Année scolaire",
            ["PeriodeNotation"] = "Période de notation",
            ["NiveauClasse"] = "Niveau de classe",
            ["TypeEvaluation"] = "Type d'évaluation",
            ["StatutEleve"] = "Statut d'élève",
            ["StatutEnseignant"] = "Statut d'enseignant",
            ["Filiere"] = "Filière",
            ["TypeFiliere"] = "Type de filière",
            ["EtablissementCycleActif"] = "Cycle de l'établissement",
            ["EtablissementTypeEnseignementActif"] = "Type d'enseignement de l'établissement",
            ["Etablissement"] = "Établissement",
            ["Paiement"] = "Paiement",
            ["Recu"] = "Reçu",
            ["Depense"] = "Dépense",
            ["Eleve"] = "Élève",
            ["CarteScolaire"] = "Carte scolaire",
            ["VisuelOfficiel"] = "Signature ou cachet",
            ["Enseignant"] = "Enseignant",
            ["Evaluation"] = "Évaluation",
            ["CreneauEdt"] = "Créneau d'emploi du temps",
            ["SessionExamen"] = "Session d'examen",
            ["CandidatExamen"] = "Candidat à un examen",
        };

    private static readonly IReadOnlyDictionary<string, string> Cles =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Type"] = "Type",
            ["Periode"] = "Période",
            ["Niveau"] = "Niveau",
            ["Montant"] = "Montant",
            ["Nom"] = "Nom",
            ["Libelle"] = "Libellé",
            ["Code"] = "Code",
            ["Cycle"] = "Cycle",
            ["Examen"] = "Examen",
            ["Annee"] = "Année",
            ["DateDebut"] = "Début",
            ["DateFin"] = "Fin",
            ["Utilisateur"] = "Compte",
            ["Role"] = "Rôle",
            ["TarifsRetires"] = "Tarifs retirés",
            ["MotifAnnulation"] = "Motif d'annulation",
            ["NomUtilisateur"] = "Compte",
            ["NomComplet"] = "Nom",
            ["Fournisseur"] = "Fournisseur",
            ["NumeroAgrement"] = "Numéro d'agrément",
            ["CompteCommeActif"] = "Compte comme actif",
            ["Seuil"] = "Seuil de passage",
            ["DelaiJustificationJours"] = "Délai de justification (jours)",
            ["CapaciteMaxClasse"] = "Capacité maximale par classe",
            ["BlocageBulletinSiImpaye"] = "Bulletin bloqué si impayé",
            ["Eleve"] = "Élève",
            ["Enseignant"] = "Enseignant",
            ["Matricule"] = "Matricule",
            ["Statut"] = "Statut",
            ["Motif"] = "Motif",
            ["Champs"] = "Champs modifiés",
            ["Evaluation"] = "Évaluation",
            ["Bareme"] = "Barème",
            ["Coefficient"] = "Coefficient",
            ["Numero"] = "Numéro",
            ["Image"] = "Image",
            ["Empreinte"] = "Empreinte",
        };

    private static readonly IReadOnlyDictionary<string, string> Cycles =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Prescolaire"] = "Préscolaire",
            ["Primaire"] = "Primaire",
            ["College"] = "Collège",
            ["Lycee"] = "Lycée",
        };

    private static readonly IReadOnlyDictionary<string, string> Examens =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["aucun"] = "Aucun",
            ["Bepc"] = "BEPC",
            ["Baccalaureat"] = "Baccalauréat",
            ["Cap"] = "CAP",
            ["Bep"] = "BEP",
            ["BacPro"] = "Bac Pro",
            ["Bts"] = "BTS",
        };

    /// <summary>Clés qui n'ont de sens que pour le programme : l'action (« Mot de passe réinitialisé ») et l'entité (« Compte utilisateur ») disent déjà tout.</summary>
    private static readonly HashSet<string> DrapeauxInternes = new(StringComparer.OrdinalIgnoreCase) { "reinitialisation" };

    private const int ProfondeurJsonMax = 6;
    private const int LongueurValeurMax = 160;

    private static readonly Regex SequenceUnicode = new(@"\\u([0-9a-fA-F]{4})", RegexOptions.Compiled);

    private static readonly Regex FormeIso = new(@"^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?$", RegexOptions.Compiled);

    /// <summary>Libellé et couleur du badge d'une action. Un code inconnu reste lisible et neutre.</summary>
    public static (string Libelle, VarianteBadgeAudit Variante) Action(string? code) =>
        code is not null && Actions.TryGetValue(code, out var connu) ? connu : (Humaniser(code), VarianteBadgeAudit.Neutral);

    public static string Module(string? code) =>
        string.IsNullOrWhiteSpace(code) ? "—" : Modules.TryGetValue(code, out var libelle) ? libelle : Humaniser(code);

    public static string Entite(string? code) =>
        string.IsNullOrWhiteSpace(code) ? "—" : Entites.TryGetValue(code, out var libelle) ? libelle : Humaniser(code);

    /// <summary>Les codes d'action dont le LIBELLÉ contient <paramref name="terme"/> (sans tenir compte de la casse, des accents ni des espaces) : la recherche texte
    /// du journal traduit ce que l'utilisateur tape (« mot de passe ») en ce que la base contient (« changement_mot_de_passe »).</summary>
    public static IReadOnlyList<string> ActionsCorrespondant(string? terme) => Correspondants(terme, Actions.Select(a => (a.Key, a.Value.Libelle)));

    public static IReadOnlyList<string> ModulesCorrespondant(string? terme) => Correspondants(terme, Modules.Select(m => (m.Key, m.Value)));

    public static IReadOnlyList<string> EntitesCorrespondant(string? terme) => Correspondants(terme, Entites.Select(e => (e.Key, e.Value)));

    /// <summary>Les modules connus, pour le filtre (code et libellé).</summary>
    public static IReadOnlyList<(string Code, string Libelle)> ModulesConnus => Modules.Select(m => (m.Key, m.Value)).ToList();

    /// <summary>Les actions connues, pour le filtre (code et libellé).</summary>
    public static IReadOnlyList<(string Code, string Libelle)> ActionsConnues => Actions.Select(a => (a.Key, a.Value.Libelle)).ToList();

    /// <summary>Le détail lisible d'une entrée, d'après ses valeurs (JSON « {"Clé":"Valeur"} », ou l'ancien format « Clé=Valeur;Clé=Valeur » en repli) : l'ancien → le nouveau pour
    /// ce qui a changé (« Montant : 45 000 → 50 000 FCFA »), précédé du contexte inchangé (« Type : Scolarité · Niveau : 6ème »). Sans valeur : « — ». Ne lève jamais : un format
    /// inattendu est affiché tel quel, jamais perdu.</summary>
    public static string Detail(string? anciennes, string? nouvelles)
    {
        var avant = Analyser(anciennes);
        var apres = Analyser(nouvelles);

        if (avant.Count == 0 && apres.Count == 0)
        {
            return "—";
        }

        if (avant.Count == 0 || apres.Count == 0)
        {
            return string.Join(" · ", (avant.Count == 0 ? apres : avant).Select(p => $"{Cle(p.Cle)} : {Valeur(p.Cle, p.Valeur)}"));
        }

        var contexte = new List<string>();
        var changements = new List<string>();
        foreach (var (cle, valeur) in apres)
        {
            var ancien = avant.FirstOrDefault(p => p.Cle == cle);
            if (ancien.Cle is null || ancien.Valeur == valeur)
            {
                contexte.Add($"{Cle(cle)} : {Valeur(cle, valeur)}");
            }
            else
            {
                changements.Add($"{Cle(cle)} : {Valeur(cle, ancien.Valeur)} → {Valeur(cle, valeur)}");
            }
        }

        return string.Join(" · ", contexte.Concat(changements));
    }

    /// <summary>Les paires (clé, valeur) lisibles d'une chaîne d'audit. Le journal contient DEUX formats : « Clé=Valeur;Clé=Valeur » (services locaux du poste) et du JSON
    /// (gestionnaires du serveur : paiements, dépenses, annulations, création de compte, synchronisation), dont les accents sont écrits « é » et qui porte des
    /// identifiants (GUID) sans aucun sens pour un lecteur. Le JSON est donc décodé, et les identifiants techniques sont écartés (RAPPORT.md §104).</summary>
    private static List<(string Cle, string Valeur)> Analyser(string? valeurs)
    {
        var texte = valeurs is null ? "" : EnleverCaracteresDeControle(valeurs).Trim();
        if (texte.Length == 0)
        {
            return [];
        }

        var paires = new List<(string Cle, string Valeur)>();
        var ressembleAuJson = texte[0] is '{' or '[';
        if (!(ressembleAuJson && TenterJson(texte, paires)))
        {
            paires.Clear();
            paires.AddRange(DepuisClesValeurs(ressembleAuJson ? EnleverStructureJson(texte) : texte));
        }

        return paires
            .Select(p => (p.Cle, Valeur: Epurer(p.Valeur)))
            .Where(p => !EstTechnique(p.Cle, p.Valeur))
            .ToList();
    }

    private static IEnumerable<(string Cle, string Valeur)> DepuisClesValeurs(string texte)
    {
        foreach (var morceau in texte.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var egal = morceau.IndexOf('=');
            yield return egal <= 0 ? ("", morceau) : (morceau[..egal].Trim(), morceau[(egal + 1)..].Trim());
        }
    }

    private static bool TenterJson(string texte, List<(string Cle, string Valeur)> paires)
    {
        try
        {
            using var document = JsonDocument.Parse(texte, new JsonDocumentOptions { MaxDepth = ProfondeurJsonMax });
            Aplatir(document.RootElement, "", paires);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Aplatit un élément JSON en paires : l'objet donne une paire par propriété, un tableau de valeurs simples une seule paire (« a, b »). La valeur est DÉCODÉE
    /// (« Réunion » → « Réunion »). Un null ne dit rien : il est omis.</summary>
    private static void Aplatir(JsonElement element, string nom, List<(string Cle, string Valeur)> paires)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var propriete in element.EnumerateObject())
                {
                    Aplatir(propriete.Value, propriete.Name, paires);
                }

                break;
            case JsonValueKind.Array:
                var elements = element.EnumerateArray().ToList();
                if (elements.All(e => e.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False))
                {
                    paires.Add((nom, string.Join(", ", elements.Select(TexteSimple))));
                }
                else
                {
                    elements.ForEach(e => Aplatir(e, nom, paires));
                }

                break;
            case JsonValueKind.Null or JsonValueKind.Undefined:
                break;
            default:
                paires.Add((nom, TexteSimple(element)));
                break;
        }
    }

    private static string TexteSimple(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? "",
        JsonValueKind.True => "True",
        JsonValueKind.False => "False",
        JsonValueKind.Number when element.TryGetDecimal(out var nombre) => nombre.ToString("0.##########", CultureInfo.InvariantCulture),
        _ => element.GetRawText(),
    };

    /// <summary>Un JSON mal formé (jamais produit par le serveur, mais une base peut contenir n'importe quoi) : on retire l'accolade et les guillemets plutôt que de les montrer.</summary>
    private static string EnleverStructureJson(string texte) =>
        texte.Replace("\":", "=", StringComparison.Ordinal).Replace(',', ';').Replace("{", "").Replace("}", "").Replace("[", "").Replace("]", "").Replace("\"", "");

    /// <summary>Ce qu'un lecteur ne doit jamais voir : un identifiant (GUID) et les drapeaux internes que l'action et l'entité disent déjà.</summary>
    private static bool EstTechnique(string cle, string valeur) =>
        Guid.TryParse(valeur, out _) || DrapeauxInternes.Contains(cle);

    private static string EnleverCaracteresDeControle(string texte) =>
        string.Create(texte.Length, texte, static (cible, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                cible[i] = char.IsControl(source[i]) ? ' ' : source[i];
            }
        });

    /// <summary>Rend une valeur affichable : séquences « \uXXXX » restées littérales décodées, caractère de remplacement (U+FFFD) et espaces invisibles retirés, espaces multiples
    /// réduits, longueur bornée.</summary>
    private static string Epurer(string valeur)
    {
        var decode = SequenceUnicode.Replace(valeur, m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
        var sortie = new StringBuilder(decode.Length);
        var espacePrecedent = false;
        foreach (var c in decode)
        {
            if (c is '�' or '​' or '‌' or '‍' or '﻿')
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (!espacePrecedent && sortie.Length > 0)
                {
                    sortie.Append(' ');
                }

                espacePrecedent = true;
                continue;
            }

            sortie.Append(c);
            espacePrecedent = false;
        }

        var propre = sortie.ToString().TrimEnd();
        return propre.Length <= LongueurValeurMax ? propre : propre[..(LongueurValeurMax - 1)].TrimEnd() + "…";
    }

    private static bool AnalyserJson(string valeurs, List<(string, string)> resultat)
    {
        try
        {
            using var document = JsonDocument.Parse(valeurs);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (var propriete in document.RootElement.EnumerateObject())
            {
                resultat.Add((propriete.Name, ValeurJson(propriete.Value)));
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string ValeurJson(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.True => "True",
        JsonValueKind.False => "False",
        JsonValueKind.Null => "",
        JsonValueKind.String => element.GetString() ?? "",
        _ => element.GetRawText(),
    };

    private static string Cle(string cle) => cle.Length == 0 ? "Valeur" : Cles.TryGetValue(cle, out var libelle) ? libelle : Humaniser(cle);

    private static string Valeur(string cle, string valeur)
    {
        if (cle == "Montant" && decimal.TryParse(valeur, NumberStyles.Number, CultureInfo.InvariantCulture, out var montant))
        {
            return MontantsFcfa.Formater(montant);
        }

        if (cle == "Seuil" && decimal.TryParse(valeur, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
        {
            return valeur.Replace('.', ',');
        }

        if (cle == "Cycle" && Cycles.TryGetValue(valeur, out var cycle))
        {
            return cycle;
        }

        if (cle == "Examen" && Examens.TryGetValue(valeur, out var examen))
        {
            return examen;
        }

        if (FormeIso.IsMatch(valeur) && DateTime.TryParse(valeur, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date))
        {
            // Une date sans heure (minuit) se lit telle quelle ; sinon l'instant UTC du serveur est ramené à l'heure du poste.
            if (date.TimeOfDay == TimeSpan.Zero)
            {
                return date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }

            return (date.Kind == DateTimeKind.Utc ? date.ToLocalTime() : date).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        return valeur switch
        {
            "True" => "Oui",
            "False" => "Non",
            "" => "—",
            _ => valeur,
        };
    }

    private static IReadOnlyList<string> Correspondants(string? terme, IEnumerable<(string Code, string Libelle)> source)
    {
        var cleTerme = TexteNormalise.Cle(terme);
        return cleTerme.Length == 0
            ? []
            : source.Where(s => TexteNormalise.Cle(s.Libelle).Contains(cleTerme, StringComparison.Ordinal) || TexteNormalise.Cle(s.Code).Contains(cleTerme, StringComparison.Ordinal))
                .Select(s => s.Code).ToList();
    }

    /// <summary>« mot_de_passe » ou « MotDePasse » → « Mot de passe » : un code que le dictionnaire ne connaît pas reste lisible.</summary>
    internal static string Humaniser(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return "—";
        }

        var mots = new StringBuilder();
        for (var i = 0; i < code.Length; i++)
        {
            var c = code[i];
            if (c is '_' or '-')
            {
                mots.Append(' ');
            }
            else
            {
                if (i > 0 && char.IsUpper(c) && char.IsLower(code[i - 1]))
                {
                    mots.Append(' ');
                }

                mots.Append(mots.Length == 0 ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
            }
        }

        return mots.ToString().Trim();
    }
}
