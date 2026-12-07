using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.ImportNotes;

public enum StatutCelluleNotes { Vide, Nouvelle, Identique, Differente, Erreur, Ignoree }

/// <summary>Une case du fichier comparée à la base. <see cref="Ancienne"/> : la note enregistrée au moment de la vérification (null : aucune).</summary>
public sealed record CelluleNotes(
    string Feuille, Guid EvaluationId, string Evaluation, decimal Bareme, Guid EleveId, string Eleve, string Brut,
    StatutCelluleNotes Statut, decimal? Valeur, bool Absent, NoteActuelle? Ancienne, string? Message)
{
    public string TexteNouvelle => ControleImportNotes.Texte(Valeur, Absent);
    public string TexteAncienne => Ancienne is null ? "—" : ControleImportNotes.Texte(Ancienne.Valeur, Ancienne.Absent);
}

/// <summary>Le fichier comparé à la base : les cases, et les messages sur ce qui a été écarté (colonne verrouillée, élève inconnu…).</summary>
public sealed record ResultatControleNotes(IReadOnlyList<CelluleNotes> Cellules, IReadOnlyList<string> Ecartes);

/// <summary>Travail 20b : lecture et vérification du fichier rempli. Fonctions pures. La règle des notes est celle de la saisie à l'écran :
/// un nombre = la note, ABS = absent (compte 0), NN ou DISP = non noté (ne compte pas), case vide = rien n'est enregistré.</summary>
public static class ControleImportNotes
{
    public static string Texte(decimal? valeur, bool absent) => absent ? "ABS" : valeur is { } v ? ReglesNote.FormaterNombre(v) : "NN";

    /// <summary>Lit et vérifie la feuille « GenieSchool ». Erreur si elle manque, si la clé de l'école n'est pas sur le poste, ou si la signature ne correspond pas.</summary>
    public static (EnteteImportNotes? Entete, string? Erreur) LireEntete(ClasseurLu classeur, byte[]? cle)
    {
        if (classeur.Erreur is not null) return (null, classeur.Erreur);
        var technique = classeur.Feuilles.FirstOrDefault(f => f.Nom == ModeleImportNotes.FeuilleTechnique);
        if (technique is null || technique.Lignes.Count == 0 || technique.Lignes[0].ElementAtOrDefault(1) != "modele-notes")
            return (null, "Ce fichier n'est pas un modèle de notes GénieSchool : téléchargez le modèle depuis cette fenêtre, remplissez-le, puis déposez-le ici.");
        if (cle is null)
            return (null, "La clé de sécurité de l'école n'est pas encore sur ce poste : synchronisez, puis réessayez.");

        string Valeur(string cleLigne, int i = 1) => technique.Lignes.FirstOrDefault(l => l.Length > i && l[0] == cleLigne)?[i] ?? "";
        try
        {
            var feuilles = technique.Lignes.Where(l => l.Length >= 3 && l[0] == "feuille")
                .Select(l => (l[1], Guid.Parse(l[2]), (IReadOnlyList<Guid>)Ids(l.ElementAtOrDefault(3)))).ToList();
            var entete = new EnteteImportNotes(Guid.Parse(Valeur("etablissement")), Guid.Parse(Valeur("classe")), Valeur("classe", 2),
                Guid.Parse(Valeur("periode")), Valeur("periode", 2), feuilles, Ids(Valeur("eleves")));
            return SignatureImportNotes.Verifier(entete, Valeur("signature"), cle) ? (entete, null) : (null, SignatureImportNotes.MessageModifie);
        }
        catch (FormatException)
        {
            return (null, SignatureImportNotes.MessageModifie);
        }
    }

    /// <summary>Le fichier est-il celui de la classe et de la période choisies ? Sinon, la consigne à suivre.</summary>
    public static string? VerifierContexte(EnteteImportNotes entete, Guid classeId, string classe, Guid periodeId, string periode) =>
        entete.ClasseId != classeId ? $"Ce fichier est celui de {entete.Classe} : choisissez {entete.Classe} ou téléchargez le modèle de {classe}."
        : entete.PeriodeId != periodeId ? $"Ce fichier est celui de la période {entete.Periode} : choisissez {entete.Periode} ou téléchargez le modèle de {periode}."
        : null;

    private static List<Guid> Ids(string? texte) =>
        string.IsNullOrWhiteSpace(texte) ? [] : texte.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Guid.Parse).ToList();

    /// <summary>Compare chaque case des feuilles signées à la base actuelle. L'ordre des lignes est libre ; une ligne retirée n'a simplement pas de note.
    /// Erreur globale (fichier refusé) si la rangée cachée des évaluations a été touchée.</summary>
    public static (ResultatControleNotes? Resultat, string? Erreur) Comparer(ClasseurLu classeur, EnteteImportNotes entete, DonneesImportNotes actuelles)
    {
        var cellules = new List<CelluleNotes>();
        var ecartes = new List<string>();
        var signes = entete.Eleves.ToHashSet();
        var eleves = actuelles.Eleves.ToDictionary(e => e.Id);
        var evaluations = actuelles.Matieres.SelectMany(m => m.Evaluations).ToDictionary(e => e.Id);

        foreach (var (nomFeuille, _, idsEvaluations) in entete.Feuilles)
        {
            var feuille = classeur.Feuilles.FirstOrDefault(f => f.Nom == nomFeuille);
            if (feuille is null) { ecartes.Add($"La feuille « {nomFeuille} » a été supprimée ou renommée : ses notes ne sont pas importées."); continue; }
            var ligneIds = feuille.Lignes.FirstOrDefault(l => l.Length > 0 && l[0] == ModeleImportNotes.MarqueIds);
            var idsLus = ligneIds?.Skip(ModeleImportNotes.PremiereColonneNote).Where(v => v.Length > 0).ToList() ?? [];
            if (!idsLus.SequenceEqual(idsEvaluations.Select(i => i.ToString()))) return (null, SignatureImportNotes.MessageModifie);

            var colonnes = new List<(int Index, EvaluationImport Evaluation)>();
            for (var j = 0; j < idsEvaluations.Count; j++)
            {
                if (!evaluations.TryGetValue(idsEvaluations[j], out var ev)) { ecartes.Add($"{nomFeuille} : une évaluation du fichier n'existe plus, sa colonne est ignorée."); continue; }
                if (ev.Verrou is not null) { ecartes.Add($"🔒 {nomFeuille} · {ev.Verrou}"); continue; }
                colonnes.Add((ModeleImportNotes.PremiereColonneNote + j, ev));
            }

            var vus = new HashSet<Guid>();
            var doublons = feuille.Lignes.Where(l => l.Length > 0 && Guid.TryParse(l[0], out _)).GroupBy(l => Guid.Parse(l[0])).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
            foreach (var l in feuille.Lignes)
            {
                if (l.Length == 0 || l[0] == ModeleImportNotes.MarqueIds) continue;
                var nom = $"{l.ElementAtOrDefault(2)} {l.ElementAtOrDefault(3)}".Trim();
                var aDesNotes = l.Skip(ModeleImportNotes.PremiereColonneNote).Any(c => !string.IsNullOrWhiteSpace(c));
                if (!Guid.TryParse(l[0], out var id))
                {
                    if (l[0].Length == 0 && aDesNotes && nom.Length > 0)
                        ecartes.Add($"{nomFeuille} : {nom} n'est pas dans la classe {entete.Classe} (ligne ajoutée à la main) : ignoré.");
                    continue;
                }
                if (!signes.Contains(id)) { ecartes.Add($"{nomFeuille} : {(nom.Length > 0 ? nom : "une ligne")} n'est pas dans la classe {entete.Classe} : ignoré."); continue; }
                if (!eleves.TryGetValue(id, out var eleve)) { ecartes.Add($"{nomFeuille} : {nom} n'est plus inscrit en {entete.Classe} : ignoré."); continue; }
                if (doublons.Contains(id)) { if (vus.Add(id)) ecartes.Add($"{nomFeuille} : {eleve.NomComplet} apparaît deux fois : ses notes sont ignorées."); continue; }

                foreach (var (index, ev) in colonnes)
                {
                    var brut = l.ElementAtOrDefault(index) ?? "";
                    actuelles.Notes.TryGetValue((ev.Id, id), out var ancienne);
                    var (statut, valeur, absent, message) = Evaluer(brut, ev.Bareme, ancienne);
                    if (statut != StatutCelluleNotes.Vide)
                        cellules.Add(new CelluleNotes(nomFeuille, ev.Id, ev.Nom, ev.Bareme, id, eleve.NomComplet, brut.Trim(), statut, valeur, absent, ancienne, message));
                }
            }
        }
        return (new ResultatControleNotes(cellules, ecartes), null);
    }

    /// <summary>Lit une case (souple : virgule ou point, espaces, « 14/20 » si le barème est 20) et la compare à la note enregistrée.</summary>
    public static (StatutCelluleNotes Statut, decimal? Valeur, bool Absent, string? Message) Evaluer(string brut, decimal bareme, NoteActuelle? ancienne)
    {
        var t = brut.Replace(" ", "").Replace(" ", "").Replace(" ", "").Trim();
        if (t.Length == 0) return (StatutCelluleNotes.Vide, null, false, null);

        decimal? valeur = null;
        var absent = false;
        switch (t.ToUpperInvariant())
        {
            case "ABS" or "ABSENT": absent = true; break;
            case "NN" or "DISP" or "NONNOTE" or "NONNOTÉ": break;
            default:
                var morceaux = t.Split('/');
                if (morceaux.Length > 2 || !Nombre(morceaux[0], out var v))
                    return (StatutCelluleNotes.Erreur, null, false, $"« {brut.Trim()} » n'est pas une note : tapez un nombre, ABS, NN ou DISP.");
                if (morceaux.Length == 2 && (!Nombre(morceaux[1], out var sur) || sur != bareme))
                    return (StatutCelluleNotes.Erreur, null, false, $"« {brut.Trim()} » : cette évaluation est notée sur {ReglesNote.FormaterNombre(bareme)}.");
                v = Math.Round(v, 6); // un nombre Excel peut arriver sous la forme 12.300000000000001
                if (v > bareme) return (StatutCelluleNotes.Erreur, null, false, $"« {brut.Trim()} » dépasse {ReglesNote.FormaterNombre(bareme)}.");
                if (ReglesNote.Valider(v, false, bareme).Erreur(ReglesNote.ChampValeur) is { } erreur) return (StatutCelluleNotes.Erreur, null, false, erreur);
                valeur = v;
                break;
        }

        if (ReglesNote.ActionJournal(ancienne is not null, ancienne?.Valeur, ancienne?.Absent ?? false, valeur, absent) is null)
            return (StatutCelluleNotes.Identique, valeur, absent, null);
        if (ancienne is { Neutralisee: true })
            return (StatutCelluleNotes.Ignoree, valeur, absent, "Note neutralisée : rétablissez-la dans la saisie avant de la changer.");
        if (ancienne is not null && ReglesNote.Etat(ancienne.Valeur, ancienne.Absent) != EtatNote.NonNote)
            return (StatutCelluleNotes.Differente, valeur, absent, null);
        return (StatutCelluleNotes.Nouvelle, valeur, absent, null);
    }

    private static bool Nombre(string texte, out decimal valeur) =>
        decimal.TryParse(texte.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out valeur);
}
