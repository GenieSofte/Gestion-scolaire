using System;
using System.Collections.Generic;

namespace GenieSoft.Client.ViewModels.ImportNotes;

/// <summary>Une évaluation, telle qu'elle est en base. <paramref name="Verrou"/> : pourquoi sa colonne est ignorée (validée, annulée), sinon null.</summary>
public sealed record EvaluationImport(Guid Id, string Nom, decimal Bareme, string? Verrou);

public sealed record EleveImport(Guid Id, string Matricule, string Nom, string Prenom)
{
    public string NomComplet => $"{Nom} {Prenom}".Trim();
}

/// <summary>La note déjà enregistrée. Valeur nulle et non absent = « non noté ».</summary>
public sealed record NoteActuelle(decimal? Valeur, bool Absent, bool Neutralisee);

/// <summary>Une matière du fichier : une feuille, une colonne par évaluation.</summary>
public sealed record MatiereImport(Guid Id, string Nom, IReadOnlyList<EvaluationImport> Evaluations);

/// <summary>Ce que le poste sait d'une classe pour une période : élèves, évaluations par matière, notes déjà saisies.
/// Sert à la fois à construire le modèle (Travail 20a) et à comparer le fichier rempli (20b).</summary>
public sealed record DonneesImportNotes(
    Guid EtablissementId, Guid ClasseId, string Classe, Guid PeriodeId, string Periode,
    IReadOnlyList<MatiereImport> Matieres, IReadOnlyList<EleveImport> Eleves,
    IReadOnlyDictionary<(Guid EvaluationId, Guid EleveId), NoteActuelle> Notes);
