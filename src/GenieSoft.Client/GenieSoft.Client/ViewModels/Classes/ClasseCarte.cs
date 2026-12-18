using System;
using CommunityToolkit.Mvvm.ComponentModel;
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
///
/// Converti de record positionnel en classe observable le 2026-10-04
/// (RAPPORT.md §43) pour porter <see cref="EstSelectionne"/> — la sélection
/// groupée (Exporter) a besoin d'un état mutable par carte, impossible sur un
/// record immuable. Mêmes propriétés publiques qu'avant (même ordre, mêmes
/// types) : aucun site d'appel existant n'a besoin de changer.
/// </summary>
public sealed partial class ClasseCarte : ObservableObject
{
    public Guid Id { get; }
    public string Nom { get; }
    public CycleApi Cycle { get; }
    public TypeEnseignementApi TypeEnseignement { get; }
    public int? Capacite { get; }
    public string? Salle { get; }
    public Guid NiveauClasseId { get; }
    public Guid AnneeScolaireId { get; }
    public Guid? TitulaireEnseignantId { get; }
    public string? TitulaireNom { get; }
    public Guid? TitulaireMatiereId { get; }
    public string? TitulaireMatiere { get; }

    /// <summary>Id de l'AffectationEnseignant (ProfesseurPrincipal=true) qui porte le titulaire
    /// actuel — ajouté le 2026-10-19 (Point 7.3 de l'audit, bug « changer l'enseignant/la
    /// matière d'une classe n'est pas pris en compte ») : ModifierClasseViewModel en a besoin
    /// pour archiver explicitement l'ANCIENNE affectation avant de créer la nouvelle, au lieu
    /// de laisser deux affectations ProfesseurPrincipal=true vraies coexister pour la même
    /// classe (cause racine exacte du bug).</summary>
    public Guid? TitulaireAffectationId { get; }

    public int EffectifActuel { get; }

    /// <summary>Point 7.5 de l'audit (2026-10-19, mécanisme transverse Archiver/Réactiver) —
    /// jusqu'ici Classe n'avait aucune notion d'archivage côté client.</summary>
    public bool EstSupprime { get; }

    public bool EstActive => !EstSupprime;
    public bool EstArchivee => EstSupprime;
    public string StatutLibelle => EstSupprime ? "Archivée" : "Active";

    /// <summary>Case à cocher de la carte (2026-10-04, barre de sélection
    /// groupée/Exporter) — même idiome qu'EleveLigne.EstSelectionne/
    /// EnseignantLigne.EstSelectionne.</summary>
    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public ClasseCarte(
        Guid id, string nom, CycleApi cycle, TypeEnseignementApi typeEnseignement, int? capacite, string? salle,
        Guid niveauClasseId, Guid anneeScolaireId, Guid? titulaireEnseignantId, string? titulaireNom, Guid? titulaireMatiereId,
        string? titulaireMatiere, int effectifActuel, bool estSupprime = false, Guid? titulaireAffectationId = null)
    {
        Id = id;
        Nom = nom;
        Cycle = cycle;
        TypeEnseignement = typeEnseignement;
        Capacite = capacite;
        Salle = salle;
        NiveauClasseId = niveauClasseId;
        AnneeScolaireId = anneeScolaireId;
        TitulaireEnseignantId = titulaireEnseignantId;
        TitulaireNom = titulaireNom;
        TitulaireMatiereId = titulaireMatiereId;
        TitulaireMatiere = titulaireMatiere;
        TitulaireAffectationId = titulaireAffectationId;
        EffectifActuel = effectifActuel;
        EstSupprime = estSupprime;
    }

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
        CycleApi.Prescolaire => "Jardin d'enfants",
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
