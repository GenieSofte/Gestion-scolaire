using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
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
            ["creation"] = ("Création", VarianteBadgeAudit.Success),
            ["modification"] = ("Modification", VarianteBadgeAudit.Info),
            ["archivage"] = ("Archivage", VarianteBadgeAudit.Warn),
            ["annulation"] = ("Annulation", VarianteBadgeAudit.Warn),
            ["restauration"] = ("Restauration", VarianteBadgeAudit.Success),
            ["changement_mot_de_passe"] = ("Mot de passe changé", VarianteBadgeAudit.Info),
            ["reinitialisation_mot_de_passe"] = ("Mot de passe réinitialisé", VarianteBadgeAudit.Warn),
            ["activation_compte"] = ("Compte activé", VarianteBadgeAudit.Success),
            ["desactivation_compte"] = ("Compte désactivé", VarianteBadgeAudit.Warn),
            ["changement_role"] = ("Rôle modifié", VarianteBadgeAudit.Info),
            ["activation_cycle"] = ("Cycle activé", VarianteBadgeAudit.Info),
            ["activation_type_enseignement"] = ("Type d'enseignement activé", VarianteBadgeAudit.Info),
            ["definition_numero_agrement"] = ("Numéro d'agrément défini", VarianteBadgeAudit.Info),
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
            ["CompteCommeActif"] = "Compte comme actif",
            ["Seuil"] = "Seuil de passage",
            ["DelaiJustificationJours"] = "Délai de justification (jours)",
            ["CapaciteMaxClasse"] = "Capacité maximale par classe",
            ["BlocageBulletinSiImpaye"] = "Bulletin bloqué si impayé",
        };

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

    private static List<(string Cle, string Valeur)> Analyser(string? valeurs)
    {
        var resultat = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(valeurs))
        {
            return resultat;
        }

        // Depuis le correctif du 2026-10-17 (JournalAuditDecisions.Ajouter sérialise en
        // JSON pour rester compatible avec la colonne jsonb de Postgres), le format stocké
        // est { "Clé": valeur, ... }. L'ancien format « Clé=Valeur;Clé=Valeur » reste géré
        // en repli pour les entrées déjà écrites avant ce correctif : jamais perdu.
        if (AnalyserJson(valeurs, resultat))
        {
            return resultat;
        }

        foreach (var morceau in valeurs.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var egal = morceau.IndexOf('=');
            resultat.Add(egal <= 0 ? ("", morceau) : (morceau[..egal].Trim(), morceau[(egal + 1)..].Trim()));
        }

        return resultat;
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
