using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;

namespace GenieSoft.Client.ViewModels.ImportClasse;

/// <summary>Ce qu'une colonne du fichier contient (Travail 19a).</summary>
public enum ChampImport
{
    Ignorer, Matricule, Nom, Prenom, NomComplet, Sexe, DateNaissance, LieuNaissance, EtablissementPrecedent, NomTuteur, TelephoneTuteur,
}

/// <summary>Colonne détectée : en-tête du fichier, champ proposé, 3 exemples de valeurs (pour que l'utilisateur voie une erreur).</summary>
public sealed record ColonneDetectee(int Index, string Entete, ChampImport Champ, IReadOnlyList<string> Exemples);

/// <summary>Reconnaît les en-têtes courants (sans tenir compte des accents, majuscules, espaces, ponctuation) et trouve la ligne d'en-tête
/// dans les 10 premières (un export GénieSchool a un titre au-dessus).</summary>
public static class ColonnesImport
{
    public static readonly IReadOnlyDictionary<ChampImport, string> Libelles = new Dictionary<ChampImport, string>
    {
        [ChampImport.Ignorer] = "Ne pas importer", [ChampImport.Matricule] = "Matricule", [ChampImport.Nom] = "Nom",
        [ChampImport.Prenom] = "Prénom(s)", [ChampImport.NomComplet] = "Nom et prénom (ensemble)", [ChampImport.Sexe] = "Sexe",
        [ChampImport.DateNaissance] = "Date de naissance", [ChampImport.LieuNaissance] = "Lieu de naissance",
        [ChampImport.EtablissementPrecedent] = "Établissement précédent", [ChampImport.NomTuteur] = "Nom du parent / tuteur",
        [ChampImport.TelephoneTuteur] = "Téléphone du parent / tuteur",
    };

    // Clés normalisées (minuscules, sans accents ni séparateurs). L'ordre compte : la première règle qui reconnaît gagne.
    private static readonly (ChampImport Champ, string[] Exacts, string[] Contient)[] Regles =
    [
        (ChampImport.TelephoneTuteur, ["contact", "telephone", "tel", "telparent", "portable", "cellulaire", "numerodetelephone"], ["telephone", "tel", "contact", "portable", "mobile", "cell"]),
        (ChampImport.NomTuteur, ["parent", "tuteur", "pere", "mere"], ["tuteur", "parent", "responsable", "pere", "mere"]),
        (ChampImport.NomComplet, ["nomprenom", "nomprenoms", "nometprenom", "nometprenoms", "nomcomplet", "eleve", "nomsetprenoms", "prenometnom", "prenomsetnom"], []),
        (ChampImport.Prenom, ["prenom", "prenoms", "firstname"], ["prenom"]),
        (ChampImport.DateNaissance, ["datenaissance", "datedenaissance", "ne", "nele", "nee", "neele", "dn", "datenaiss", "birthdate"], ["datenaiss", "datedenais", "naissancedate"]),
        (ChampImport.LieuNaissance, ["lieunaissance", "lieudenaissance", "lieu", "nea", "lieunaiss"], ["lieu"]),
        (ChampImport.EtablissementPrecedent, ["etablissementprecedent", "ecoleprecedente", "provenance", "ecoledorigine", "origine"], ["precedent", "provenance", "origine"]),
        (ChampImport.Matricule, ["matricule", "mat", "numero", "nummatricule", "id", "identifiant", "nmatricule", "no"], ["matricule"]),
        (ChampImport.Sexe, ["sexe", "genre", "s", "sex", "gender", "mf", "fg"], ["sexe", "genre"]),
        (ChampImport.Nom, ["nom", "noms", "nomdefamille", "lastname", "patronyme"], ["nomdefamille", "patronyme"]),
    ];

    public static string Normaliser(string texte)
    {
        var sb = new StringBuilder();
        foreach (var c in texte.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    public static ChampImport Reconnaitre(string entete)
    {
        var cle = Normaliser(entete);
        if (cle.Length == 0) return ChampImport.Ignorer;
        foreach (var (champ, exacts, _) in Regles) if (exacts.Contains(cle)) return champ;
        foreach (var (champ, _, contient) in Regles) if (contient.Any(cle.Contains)) return champ;
        return ChampImport.Ignorer;
    }

    /// <summary>Index de la ligne d'en-tête : la première (parmi les 10 premières) avec au moins 2 colonnes reconnues ; -1 si aucune.</summary>
    public static int TrouverEntete(IReadOnlyList<string[]> lignes) =>
        lignes.Take(10).Select((l, i) => (i, n: l.Count(c => Reconnaitre(c) != ChampImport.Ignorer))).FirstOrDefault(x => x.n >= 2, (i: -1, n: 0)).i;

    /// <summary>Colonnes proposées. Un champ n'est pris qu'une fois (la 1re colonne qui le reconnaît) ; les suivantes passent à Ignorer.</summary>
    public static IReadOnlyList<ColonneDetectee> Detecter(IReadOnlyList<string[]> lignes, int ligneEntete)
    {
        var entete = lignes[ligneEntete];
        var donnees = lignes.Skip(ligneEntete + 1).ToList();
        var largeur = Math.Max(entete.Length, donnees.Count == 0 ? 0 : donnees.Max(l => l.Length));
        var pris = new HashSet<ChampImport>();
        var resultat = new List<ColonneDetectee>();
        for (var i = 0; i < largeur; i++)
        {
            var titre = i < entete.Length ? entete[i].Trim() : "";
            var champ = Reconnaitre(titre);
            if (champ != ChampImport.Ignorer && !pris.Add(champ)) champ = ChampImport.Ignorer;
            var exemples = donnees.Select(l => i < l.Length ? l[i].Trim() : "").Where(v => v.Length > 0).Take(3).ToList();
            if (titre.Length == 0 && exemples.Count == 0) continue;
            resultat.Add(new ColonneDetectee(i, titre.Length == 0 ? $"Colonne {i + 1}" : titre, champ, exemples));
        }
        return resultat;
    }

    /// <summary>Toutes les colonnes utiles sont reconnues : l'étape Colonnes peut être sautée.</summary>
    public static bool ToutReconnu(IReadOnlyList<ColonneDetectee> colonnes)
    {
        var champs = colonnes.Select(c => c.Champ).ToHashSet();
        var aNom = champs.Contains(ChampImport.NomComplet) || (champs.Contains(ChampImport.Nom) && champs.Contains(ChampImport.Prenom));
        return aNom && colonnes.All(c => c.Champ != ChampImport.Ignorer);
    }

    /// <summary>« DIALLO Awa Mariam » → (DIALLO, Awa Mariam) : les mots tout en MAJUSCULES forment le nom. Sinon le 1er mot est le nom.</summary>
    public static (string Nom, string Prenom) SeparerNomComplet(string texte)
    {
        var mots = texte.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (mots.Length == 0) return ("", "");
        if (mots.Length == 1) return (mots[0], "");
        static bool Majuscules(string m) => m.Any(char.IsLetter) && m.Where(char.IsLetter).All(char.IsUpper);
        var nom = mots.Where(Majuscules).ToList();
        if (nom.Count > 0 && nom.Count < mots.Length) return (string.Join(' ', nom), string.Join(' ', mots.Where(m => !Majuscules(m))));
        return (mots[0], string.Join(' ', mots.Skip(1)));
    }
}
