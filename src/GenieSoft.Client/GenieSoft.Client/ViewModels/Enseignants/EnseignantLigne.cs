using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Une ligne de la liste des enseignants, construite à partir de l'Api
/// réelle (GET /api/enseignants via ServiceEnseignants). EnseignantDto a été
/// retravaillé le 2026-09-20 pour exposer le profil complet
/// (CodeEnseignant/Sexe/Telephone/Qualification/Specialite, jusque-là
/// stockés côté backend mais jamais projetés par cet endpoint) : ces champs
/// sont maintenant portés ici, utilisés par la fiche complète et la modale
/// "Modifier". Les colonnes de la maquette d'origine restant absentes du
/// TABLEAU (Matière principale, Classes assignées) le demeurent : aucune
/// relation matière/classe n'est résolue par cet endpoint — collapse
/// honnête, même raisonnement qu'EleveLigne (Phase C, commit 6a78c5f).
/// </summary>
public partial class EnseignantLigne : ObservableObject
{
    public Guid Id { get; }

    public string Prenom { get; }

    public string NomFamille { get; }

    public Guid StatutEnseignantId { get; }

    public string? CodeEnseignant { get; }

    public string? Sexe { get; }

    public string? Telephone { get; }

    public string? Qualification { get; }

    public string? Specialite { get; }

    public string? Email { get; }

    /// <summary>Vide sur le poste d'un compte qui ne peut ni créer ni modifier un enseignant : le serveur ne le lui envoie pas.</summary>
    public string? NumeroCarteIdentite { get; }

    public int? AnneesExperience { get; }

    /// <summary>Matières que cet enseignant est qualifié/affecté à enseigner,
    /// de façon générale (2026-10-04) — indépendant de toute classe/année
    /// scolaire, voir le commentaire de tête d'EnseignantMatiere (Domain).</summary>
    public IReadOnlyList<Guid> MatiereIds { get; }

    /// <summary>Nom affiché dans cell-primary-name (enseignants.html:121),
    /// dans l'ordre prénom-nom comme le renvoie l'Api.</summary>
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (cell-primary,
    /// enseignants.html:120), calculées à partir du prénom et du nom (l'Api
    /// ne renvoie pas d'initiales toutes faites, contrairement aux données de
    /// démonstration d'origine).</summary>
    public string Initiales { get; }

    /// <summary>0 à 3 — pilote la teinte d'avatar (voir TeinteAvatar), même
    /// idiome purement décoratif qu'EleveLigne.TeinteIndex.</summary>
    public int TeinteIndex { get; }

    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;

    public bool Actif { get; }

    /// <summary>Libellé du badge (enseignants.html:125/245, etc.), reconverti
    /// en actif/inactif : EnseignantApiDto ne porte plus la distinction
    /// Titulaire/Vacataire de la maquette d'origine (aucun champ de statut de
    /// contrat dans le DTO de liste — seul StatutEnseignantId existe, résolu
    /// séparément via GET /api/statuts-enseignants pour le formulaire de
    /// création).</summary>
    public string StatutLibelle => Actif ? "Actif" : "Inactif";

    /// <summary>Deux booléens plutôt qu'une chaîne de classe de style — même
    /// idiome qu'EleveLigne.EstActif/EstInactif (Phase C).</summary>
    public bool EstActif => Actif;

    public bool EstInactif => !Actif;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public EnseignantLigne(
        Guid id, string prenom, string nom, Guid statutEnseignantId, bool actif,
        string? codeEnseignant = null, string? sexe = null, string? telephone = null,
        string? qualification = null, string? specialite = null, string? email = null,
        IReadOnlyList<Guid>? matiereIds = null, string? numeroCarteIdentite = null, int? anneesExperience = null)
    {
        Id = id;
        Prenom = prenom;
        NomFamille = nom;
        StatutEnseignantId = statutEnseignantId;
        Nom = $"{prenom} {nom}";
        Initiales = CalculerInitiales(prenom, nom);
        TeinteIndex = TeinteAvatar.IndexPourNom(Nom);
        Actif = actif;
        CodeEnseignant = codeEnseignant;
        Sexe = sexe;
        Telephone = telephone;
        Qualification = qualification;
        Specialite = specialite;
        Email = email;
        MatiereIds = matiereIds ?? [];
        NumeroCarteIdentite = numeroCarteIdentite;
        AnneesExperience = anneesExperience;
    }

    /// <summary>Seules façons de bâtir une ligne depuis la base : la modale « Modifier » renvoie tous les champs qu'elle reçoit,
    /// un champ oublié ici serait effacé à l'enregistrement.</summary>
    public static EnseignantLigne De(EnseignantApiDto e) =>
        new(e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif, e.CodeEnseignant, e.Sexe, e.Telephone, e.Qualification, e.Specialite,
            e.Email, e.MatiereIds, e.NumeroCarteIdentite, e.AnneesExperience);

    public static EnseignantLigne De(IdentiteEnseignant i) =>
        new(i.Id, i.Prenom, i.Nom, i.StatutEnseignantId, i.Actif, i.CodeEnseignant, i.Sexe, i.Telephone, i.Qualification, i.Specialite,
            i.Email, i.MatiereIds, i.NumeroCarteIdentite, i.AnneesExperience);

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
