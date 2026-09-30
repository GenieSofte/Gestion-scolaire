using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;

namespace GenieSoft.Client.ViewModels.Classes;

/// <summary>
/// Une carte de la grille de classes (classes.html, une par .class-card),
/// construite à partir de l'Api réelle (GET /api/classes via
/// <see cref="Services.ServiceClasses"/>), enrichie le 2026-09-20 de données
/// réelles supplémentaires calculées par ClassesListeViewModel à partir
/// d'autres endpoints déjà existants :
///
/// - Titulaire (professeur principal + matière) : dérivé de
///   GET /api/affectations-enseignants (ProfesseurPrincipal=true, filtré par
///   ClasseId), croisé avec GET /api/enseignants et GET /api/matieres pour
///   les libellés. TitulaireEnseignantId/TitulaireMatiereId (pas seulement
///   les libellés) conservés pour pré-sélectionner les ComboBox de la modale
///   "Modifier une classe". "Titulaire" plutôt que "Professeur(e)
///   principal(e)" (texte du prototype) : accorder correctement le genre
///   supposerait un champ Sexe qu'EnseignantApiDto (l'endpoint de LISTE) ne
///   renvoie pas — un texte neutre évite de deviner un genre au hasard.
/// - Effectif réel (EffectifActuel) : dérivé de GET /api/inscriptions
///   (comptage des inscriptions dont ClasseId correspond), avec barre de
///   progression réutilisant le convertisseur PourcentageEnColonneProgression
///   déjà présent dans le projet (construit à l'origine pour cet écran, resté
///   inutilisé depuis le collapse honnête qui avait retiré cette donnée).
/// - Salle : Classe porte désormais un champ Salle réel (migration
///   AjoutSalleClasseEtPermissionModification, 2026-09-20) — plus une donnée
///   manquante, comme documenté avant ce jour.
/// </summary>
/// <param name="Id">Identifiant de la classe.</param>
/// <param name="Nom">Nom de la classe (class-card-title, ex. "6ème A").</param>
/// <param name="Cycle">Cycle pédagogique — conservé pour préremplir la modale "Modifier une classe".</param>
/// <param name="TypeEnseignement">Type d'enseignement (général/professionnel).</param>
/// <param name="Capacite">Capacité maximale, si renseignée.</param>
/// <param name="Salle">Salle habituelle de la classe, si renseignée.</param>
/// <param name="NiveauClasseId">Niveau de la classe — résolu par ClassesFicheViewModel pour l'affichage réel (2026-09-30, corrige un niveau figé en dur).</param>
/// <param name="AnneeScolaireId">Année scolaire de la classe — nécessaire pour créer une affectation de titulaire (AffectationEnseignant l'exige).</param>
/// <param name="TitulaireEnseignantId">Identifiant de l'enseignant professeur principal, ou null si aucun.</param>
/// <param name="TitulaireNom">Nom complet du professeur principal de la classe, ou null si aucune affectation ProfesseurPrincipal=true n'existe pour elle.</param>
/// <param name="TitulaireMatiereId">Identifiant de la matière enseignée par le titulaire, ou null si TitulaireNom est null.</param>
/// <param name="TitulaireMatiere">Nom de la matière enseignée par le titulaire, ou null si TitulaireNom est null.</param>
/// <param name="EffectifActuel">Nombre d'élèves actuellement inscrits dans la classe (toute inscription confondue, provisoire ou définitive).</param>
public sealed record ClasseCarte(
    Guid Id, string Nom, CycleApi Cycle, TypeEnseignementApi TypeEnseignement, int? Capacite, string? Salle,
    Guid NiveauClasseId, Guid AnneeScolaireId, Guid? TitulaireEnseignantId, string? TitulaireNom, Guid? TitulaireMatiereId,
    string? TitulaireMatiere, int EffectifActuel)
{
    public string TypeEnseignementLibelle => TypeEnseignement switch
    {
        TypeEnseignementApi.General => "Général",
        TypeEnseignementApi.Professionnel => "Professionnel",
        _ => string.Empty,
    };

    public string CycleLibelle => Cycle switch
    {
        CycleApi.Primaire => "Primaire",
        CycleApi.College => "Collège",
        CycleApi.Lycee => "Lycée",
        _ => string.Empty,
    };

    public string TexteCapacite => Capacite is { } c ? $"{c} places maximum" : "Capacité non renseignée";

    public bool ASalle => !string.IsNullOrWhiteSpace(Salle);

    public bool ATitulaire => TitulaireNom is not null;

    public string TitulaireInitiales => ATitulaire ? CalculerInitiales(TitulaireNom!) : string.Empty;

    public string TitulaireDetailAffiche => ATitulaire
        ? $"Titulaire · {TitulaireMatiere}"
        : "Aucun titulaire assigné";

    /// <summary>0 à 3, ou -1 (aucune teinte, purement décoratif) quand
    /// <see cref="ATitulaire"/> est faux — même idiome qu'EleveLigne/EnseignantLigne.</summary>
    private int TeinteIndex => ATitulaire ? TeinteAvatar.IndexPourNom(TitulaireNom!) : -1;

    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;

    public string TexteEffectif => Capacite is { } c
        ? $"{EffectifActuel} / {c} élèves"
        : $"{EffectifActuel} élève(s) inscrit(s)";

    /// <summary>Pourcentage de remplissage (0-100), ou null si Capacite est
    /// absente ou nulle — condition d'affichage de la barre de progression,
    /// aucune barre n'a de sens sans dénominateur.</summary>
    public double? PourcentageRemplissage => Capacite is { } c and > 0
        ? Math.Clamp(EffectifActuel * 100.0 / c, 0, 100)
        : null;

    private static string CalculerInitiales(string nomComplet)
    {
        var parties = nomComplet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var premiere = parties.Length > 0 && parties[0].Length > 0 ? char.ToUpperInvariant(parties[0][0]) : '?';
        var seconde = parties.Length > 1 && parties[^1].Length > 0 ? char.ToUpperInvariant(parties[^1][0]) : '?';
        return $"{premiere}{seconde}";
    }
}
