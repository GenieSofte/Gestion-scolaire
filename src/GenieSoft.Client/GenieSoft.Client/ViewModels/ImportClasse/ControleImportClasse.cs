using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GenieSoft.Client.ViewModels.ImportClasse;

public enum StatutLigneImport { Pret, AVerifier, ACorriger }

/// <summary>Que faire d'une ligne « à vérifier » qui ressemble à un élève existant.</summary>
public enum DecisionLigneImport { Creer, Ignorer }

/// <summary>Élève déjà en base (pour les doublons).</summary>
public sealed record EleveExistantImport(string Matricule, string Nom, string Prenom, DateTime? DateNaissance);

/// <summary>Une ligne du fichier après contrôle (Travail 19b). Les valeurs sont celles qui seront écrites.</summary>
public sealed record LigneImportClasse(
    int NumeroLigne, string[] Cellules, string Matricule, string Nom, string Prenom, string? Sexe, DateTime? DateNaissance,
    string? LieuNaissance, string? EtablissementPrecedent, string? NomTuteur, string? TelephoneTuteur,
    StatutLigneImport Statut, IReadOnlyList<string> Messages, DecisionLigneImport Decision)
{
    public string NomAffiche => $"{Nom} {Prenom}".Trim() is { Length: > 0 } n ? n : "—";
    public bool SeraCree => Statut == StatutLigneImport.Pret || (Statut == StatutLigneImport.AVerifier && Decision == DecisionLigneImport.Creer);
    public string Raison => string.Join(" · ", Messages);
}

/// <summary>Contrôles d'un import de classe, sans accès à la base : mêmes bornes que la fiche Nouvel élève.</summary>
public static class ControleImportClasse
{
    private static readonly string[] FormatsDate = ["dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yy"];

    public static string? NormaliserSexe(string texte) =>
        ColonnesImport.Normaliser(texte) switch
        {
            "m" or "h" or "g" or "masculin" or "homme" or "garcon" or "male" or "masc" => "Masculin",
            "f" or "feminin" or "femme" or "fille" or "female" or "fem" => "Féminin",
            _ => null,
        };

    public static bool EssayerDate(string texte, out DateTime date)
    {
        texte = texte.Trim();
        if (DateTime.TryParseExact(texte, FormatsDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return true;
        // Date restée en numéro de série Excel (cellule au format Standard).
        if (double.TryParse(texte, NumberStyles.Float, CultureInfo.InvariantCulture, out var serie) && serie is > 3000 and < 80000)
        {
            date = DateTime.FromOADate(serie).Date;
            return true;
        }
        return false;
    }

    /// <summary>Téléphone gardé tel quel s'il contient 8 à 15 chiffres (avec un + facultatif en tête), sinon null.</summary>
    public static string? NormaliserTelephone(string texte)
    {
        texte = texte.Trim();
        if (texte.Length == 0) return null;
        var chiffres = new string(texte.Where(char.IsDigit).ToArray());
        var autorises = texte.All(c => char.IsDigit(c) || c is ' ' or '.' or '-' or '/' or '(' or ')' || (c == '+' && texte.IndexOf('+') == 0));
        return autorises && chiffres.Length is >= 8 and <= 15 ? (texte.StartsWith('+') ? "+" : "") + chiffres : null;
    }

    public static IReadOnlyList<LigneImportClasse> Controler(
        IReadOnlyList<string[]> lignes, int ligneEntete, IReadOnlyList<ColonneDetectee> colonnes,
        IReadOnlyCollection<EleveExistantImport> existants, bool matriculeAutomatique, DateTime aujourdhui,
        Func<int, ChampImport, string?>? correction = null, IReadOnlyDictionary<int, DecisionLigneImport>? decisions = null)
    {
        int? Index(ChampImport champ) => colonnes.FirstOrDefault(c => c.Champ == champ)?.Index;
        var resultat = new List<LigneImportClasse>();
        var matriculesBase = existants.Where(e => e.Matricule.Length > 0).ToDictionary(e => e.Matricule.Trim().ToUpperInvariant(), e => e, StringComparer.Ordinal);
        var identitesBase = existants.Where(e => e.DateNaissance is not null)
            .GroupBy(e => Identite(e.Nom, e.Prenom, e.DateNaissance!.Value)).ToDictionary(g => g.Key, g => g.First());
        var matriculesFichier = new Dictionary<string, int>();
        var identitesFichier = new Dictionary<string, int>();

        for (var i = ligneEntete + 1; i < lignes.Count; i++)
        {
            var cellules = lignes[i];
            var numero = i + 1;
            // Une correction faite dans l'aperçu remplace la cellule du fichier.
            string Lire(ChampImport champ) => correction?.Invoke(numero, champ)?.Trim() ?? (Index(champ) is { } k && k < cellules.Length ? cellules[k].Trim() : "");

            var nom = Lire(ChampImport.Nom);
            var prenom = Lire(ChampImport.Prenom);
            if (Index(ChampImport.NomComplet) is not null && (nom.Length == 0 || prenom.Length == 0))
            {
                var (n, p) = ColonnesImport.SeparerNomComplet(Lire(ChampImport.NomComplet));
                if (nom.Length == 0) nom = n;
                if (prenom.Length == 0) prenom = p;
            }
            var matricule = Lire(ChampImport.Matricule);
            var sexeTexte = Lire(ChampImport.Sexe);
            var dateTexte = Lire(ChampImport.DateNaissance);
            var lieu = Lire(ChampImport.LieuNaissance);
            var precedent = Lire(ChampImport.EtablissementPrecedent);
            var nomTuteur = Lire(ChampImport.NomTuteur);
            var telTexte = Lire(ChampImport.TelephoneTuteur);

            var erreurs = new List<string>();
            var avertissements = new List<string>();
            if (nom.Length == 0) erreurs.Add("Nom manquant");
            else if (nom.Length > 100) erreurs.Add("Nom trop long (100 caractères au plus)");
            if (prenom.Length == 0) erreurs.Add("Prénom manquant");
            else if (prenom.Length > 100) erreurs.Add("Prénom trop long (100 caractères au plus)");
            if (matricule.Length == 0 && !matriculeAutomatique) erreurs.Add("Matricule manquant (la numérotation est manuelle)");
            else if (matricule.Length > 50) erreurs.Add("Matricule trop long (50 caractères au plus)");

            var sexe = NormaliserSexe(sexeTexte);
            if (sexe is null) erreurs.Add(sexeTexte.Length == 0 ? "Sexe manquant" : $"Sexe « {sexeTexte} » non reconnu (M ou F)");

            DateTime? naissance = null;
            if (dateTexte.Length == 0) erreurs.Add("Date de naissance manquante");
            else if (!EssayerDate(dateTexte, out var d)) erreurs.Add($"Date « {dateTexte} » illisible (JJ/MM/AAAA)");
            else if (d.Date > aujourdhui.Date) erreurs.Add("Date de naissance dans le futur");
            else if (d.Date < aujourdhui.Date.AddYears(-100)) erreurs.Add("Date de naissance improbable");
            else naissance = d.Date;

            if (lieu.Length > 100) erreurs.Add("Lieu de naissance trop long (100 caractères au plus)");
            if (precedent.Length > 150) erreurs.Add("Établissement précédent trop long (150 caractères au plus)");

            var telephone = NormaliserTelephone(telTexte);
            if (telTexte.Length > 0 && telephone is null) avertissements.Add($"Tél. « {telTexte} » illisible : importé sans parent");
            else if (telephone is null && nomTuteur.Length > 0) avertissements.Add("Parent sans téléphone : importé sans parent");

            var decision = DecisionLigneImport.Creer;
            var cleMatricule = matricule.ToUpperInvariant();
            if (cleMatricule.Length > 0)
            {
                if (matriculesFichier.TryGetValue(cleMatricule, out var premiere)) erreurs.Add($"Matricule déjà utilisé ligne {premiere}");
                else matriculesFichier[cleMatricule] = numero;
                if (matriculesBase.TryGetValue(cleMatricule, out var porteur))
                {
                    avertissements.Add($"Matricule déjà attribué à {porteur.Nom} {porteur.Prenom}");
                    decision = DecisionLigneImport.Ignorer;
                }
            }
            if (naissance is { } dn && nom.Length > 0 && prenom.Length > 0)
            {
                var cle = Identite(nom, prenom, dn);
                if (identitesFichier.TryGetValue(cle, out var premiere)) erreurs.Add($"Même élève que ligne {premiere}");
                else identitesFichier[cle] = numero;
                if (identitesBase.ContainsKey(cle) && decision == DecisionLigneImport.Creer)
                {
                    avertissements.Add($"Existe déjà (né le {dn:dd/MM/yyyy})");
                    decision = DecisionLigneImport.Ignorer;
                }
            }

            if (avertissements.Count > 0 && decisions?.TryGetValue(numero, out var choisie) == true) decision = choisie;
            var statut = erreurs.Count > 0 ? StatutLigneImport.ACorriger : avertissements.Count > 0 ? StatutLigneImport.AVerifier : StatutLigneImport.Pret;
            resultat.Add(new LigneImportClasse(numero, cellules, matricule, nom, prenom, sexe, naissance,
                lieu.Length == 0 ? null : lieu, precedent.Length == 0 ? null : precedent,
                nomTuteur.Length == 0 ? null : nomTuteur, telephone,
                statut, [.. erreurs, .. avertissements], decision));
        }
        return resultat;
    }

    private static string Identite(string nom, string prenom, DateTime naissance) =>
        $"{ColonnesImport.Normaliser(nom)}|{ColonnesImport.Normaliser(prenom)}|{naissance:yyyyMMdd}";
}
