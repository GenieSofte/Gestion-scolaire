using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>Une ligne de la liste exportée (RAPPORT.md §160).</summary>
public sealed record EleveExporte(
    string Matricule, string Nom, string Prenom, string Classe, string Sexe, DateTime? DateNaissance, int? Age, string LieuNaissance, string Statut)
{
    public bool EstFille => Sexe.StartsWith('F');
    public bool EstGarcon => Sexe.StartsWith('M');
}

/// <summary>La liste des élèves à exporter : exactement ce que l'écran montre (filtres de classe, de statut et recherche, ou la
/// sélection cochée), triée par classe puis par nom, avec ce qu'il faut pour l'en-tête du document.
/// <paramref name="ClasseUnique"/> : la liste est celle d'une seule classe (son nom va dans le titre, la colonne Classe disparaît du PDF).</summary>
public sealed record ExportListeEleves(
    string Ecole, byte[]? Logo, string Annee, string? ClasseUnique, string Filtres, IReadOnlyList<EleveExporte> Eleves, DateTime EditeLe, string EditePar)
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public string Titre => ClasseUnique is null ? "Liste des élèves" : $"Liste des élèves — {ClasseUnique}";
    public int Filles => Eleves.Count(e => e.EstFille);
    public int Garcons => Eleves.Count(e => e.EstGarcon);
    public string EditeLeTexte => EditeLe.ToString("dd/MM/yyyy 'à' HH:mm", Fr);

    /// <summary>« eleves-6eme-a-2026-11-20.xlsx », « eleves-ecole-2026-11-20.pdf ».</summary>
    public string NomFichier(string extension) =>
        ExportDocuments.NommerFichier($"eleves {ClasseUnique ?? "ecole"} {EditeLe:yyyy-MM-dd}", extension);

    /// <summary>Construit les lignes : tri par classe (les « Non inscrit » à la fin) puis nom et prénom ; âge révolu au jour de l'export.</summary>
    public static IReadOnlyList<EleveExporte> Lignes(IEnumerable<EleveLigne> eleves, Func<Guid, string?> classeDe, DateTime aujourdHui) =>
        eleves
            .Select(e => new EleveExporte(
                e.Matricule, e.NomFamille.Trim().ToUpper(Fr), e.Prenom.Trim(), classeDe(e.Id) ?? NonInscrit,
                string.IsNullOrWhiteSpace(e.Sexe) ? "—" : e.Sexe!, e.DateNaissance == default ? null : e.DateNaissance,
                e.DateNaissance == default ? null : Age(e.DateNaissance, aujourdHui), string.IsNullOrWhiteSpace(e.LieuNaissance) ? "—" : e.LieuNaissance!,
                e.StatutLibelle))
            .OrderBy(e => e.Classe == NonInscrit).ThenBy(e => e.Classe, StringComparer.Create(Fr, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace))
            .ThenBy(e => e.Nom, StringComparer.Create(Fr, true)).ThenBy(e => e.Prenom, StringComparer.Create(Fr, true))
            .ToList();

    public const string NonInscrit = "Non inscrit";

    public static int Age(DateTime naissance, DateTime aujourdHui)
    {
        var age = aujourdHui.Year - naissance.Year;
        return naissance.Date > aujourdHui.Date.AddYears(-age) ? age - 1 : age;
    }
}
