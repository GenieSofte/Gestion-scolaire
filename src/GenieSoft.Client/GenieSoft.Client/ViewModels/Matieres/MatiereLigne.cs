using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Une ligne de la liste des matières (matieres.html:117-265 pour la mise en
/// forme d'origine). Retravaillée le 2026-09-20 (recommandation UX/UI
/// validée) : <c>MatiereDto</c> ne porte que Id/Nom/Code, mais les colonnes
/// Cycle/Coefficient/Enseignants de la maquette d'origine sont désormais
/// RECALCULÉES en direct par MatieresListeViewModel depuis les vraies
/// données (GET /api/coefficients-matiere + GET /api/affectations-enseignants),
/// au lieu d'être retirées (collapse honnête, comme avant) OU inventées
/// (comme la maquette). Un coefficient de matière est rattaché à un niveau de
/// classe ET une année scolaire (voir CoefficientMatiere côté domaine) — donc
/// "Cycle" et "Coefficient" ne sont plus des propriétés indépendantes de la
/// matière : ce sont des résumés dérivés des coefficients réellement
/// configurés, jamais désynchronisables par construction.
///
/// ATTENTION NOMMAGE : type DIFFÉRENT de GenieSoft.Client.ViewModels.Classes.MatiereLigne
/// (tableau "Matières et enseignants" de la fiche classe) — même nom de
/// classe, namespace différent, aucun conflit qualifié.
/// </summary>
public partial class MatiereLigne : ObservableObject
{
    public Guid Id { get; }

    /// <summary>Nom affiché dans cell-primary-name (matieres.html:121, etc.).</summary>
    public string Nom { get; }

    /// <summary>Code de la matière (ex. "MATH"), optionnel côté Api.</summary>
    public string? Code { get; }

    public string CodeAffiche => Code is { Length: > 0 } ? $"Code {Code}" : string.Empty;

    /// <summary>Initiales affichées dans l'avatar (2 premières lettres du nom).</summary>
    public string Initiales { get; }

    /// <summary>0 à 3 — pilote la teinte d'avatar, même idiome purement
    /// décoratif qu'EleveLigne/EnseignantLigne.TeinteIndex.</summary>
    public int TeinteIndex { get; }

    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;

    /// <summary>"Collège, Lycée" — dérivé des niveaux où un coefficient est
    /// configuré pour cette matière ; "Non configuré" (affiché en muted par
    /// la vue) si aucun coefficient n'existe encore.</summary>
    public string CyclesAffiche { get; }

    public bool CyclesConfigures { get; }

    /// <summary>"4" si un coefficient unique, "1 – 4" si plusieurs valeurs
    /// selon le niveau, "—" (muted) si aucun coefficient configuré.</summary>
    public string CoefficientAffiche { get; }

    public int NombreEnseignants { get; }

    public string EnseignantsAffiche => NombreEnseignants switch
    {
        0 => "Aucun enseignant",
        1 => "1 enseignant",
        _ => $"{NombreEnseignants} enseignants",
    };

    public int NombreClasses { get; }

    /// <summary>Point 10.1 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici une matière archivée disparaissait purement et simplement (EfMatiereRepository
    /// filtrait "!EstSupprime"), sans aucun moyen de la retrouver pour la réactiver.</summary>
    public bool EstSupprime { get; }

    public bool EstActive => !EstSupprime;
    public bool EstArchivee => EstSupprime;
    public string StatutLibelle => EstSupprime ? "Archivée" : "Active";

    /// <summary>Place de la matière sur le bulletin (RAPPORT.md §119), son groupe de sous-total et sa nature (ordinaire, EPS, conduite…).</summary>
    public int OrdreBulletin { get; }

    public string? GroupeBulletin { get; }

    public NatureMatiere Nature { get; }

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public MatiereLigne(
        Guid id, string nom, string? code, string cyclesAffiche, string coefficientAffiche,
        int nombreEnseignants, int nombreClasses, bool estSupprime = false,
        int ordreBulletin = 0, string? groupeBulletin = null, NatureMatiere nature = NatureMatiere.Normale)
    {
        OrdreBulletin = ordreBulletin;
        GroupeBulletin = groupeBulletin;
        Nature = nature;
        Id = id;
        Nom = nom;
        Code = code;
        Initiales = nom.Length >= 2 ? nom[..2].ToUpperInvariant() : nom.ToUpperInvariant();
        TeinteIndex = TeinteAvatar.IndexPourNom(nom);
        CyclesAffiche = cyclesAffiche;
        CyclesConfigures = cyclesAffiche != "Non configuré";
        CoefficientAffiche = coefficientAffiche;
        NombreEnseignants = nombreEnseignants;
        NombreClasses = nombreClasses;
        EstSupprime = estSupprime;
    }
}
