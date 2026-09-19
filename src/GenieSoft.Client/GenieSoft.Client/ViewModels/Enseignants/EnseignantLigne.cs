using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Utilitaires;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>
/// Une ligne de la liste des enseignants, construite à partir de l'Api
/// réelle (GET /api/enseignants via ServiceEnseignants). Ne porte que les
/// champs qu'EnseignantApiDto fournit aujourd'hui (Id, Prenom, Nom, Actif) —
/// les colonnes de la maquette d'origine (enseignants.html:117-295 : Matière
/// principale en cell-primary-sub, Classes assignées, Téléphone) ont été
/// retirées : aucune n'est projetée par cet endpoint de liste, même si le
/// téléphone est bien stocké côté backend à la création (voir
/// CreerEnseignantApiRequest.Telephone dans ServiceEnseignants.cs) — collapse
/// honnête, même raisonnement qu'EleveLigne (Phase C, commit 6a78c5f) pour
/// Classe/Tuteur/Paiement/Dernière activité.
/// </summary>
public partial class EnseignantLigne : ObservableObject
{
    public Guid Id { get; }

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

    public EnseignantLigne(Guid id, string prenom, string nom, bool actif)
    {
        Id = id;
        Nom = $"{prenom} {nom}";
        Initiales = CalculerInitiales(prenom, nom);
        TeinteIndex = TeinteAvatar.IndexPourNom(Nom);
        Actif = actif;
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
