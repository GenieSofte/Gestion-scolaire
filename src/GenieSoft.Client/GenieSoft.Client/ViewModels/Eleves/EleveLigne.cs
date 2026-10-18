using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Utilitaires;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Une ligne de la liste des élèves, construite à partir de l'Api réelle
/// (GET /api/eleves). Ne porte que les champs que l'Api fournit aujourd'hui
/// (nom, matricule, actif/inactif) — les colonnes de la maquette d'origine
/// (classe, tuteur, statut de paiement, dernière activité) ont été retirées :
/// aucun endpoint ne les fournit encore (voir backend/README.md, EleveDto).
/// Prenom/DateNaissance/Sexe ajoutés le 2026-09-21 (refonte Élèves validée) :
/// nécessaires à la modale "Modifier l'élève" (voir ModifierEleveViewModel),
/// même raisonnement que l'extension d'EnseignantLigne le 2026-09-20 pour
/// exposer le profil complet.
/// </summary>
public partial class EleveLigne : ObservableObject
{
    public Guid Id { get; }
    public string Prenom { get; }
    public string NomFamille { get; }
    public string Nom { get; }
    public DateTime DateNaissance { get; }
    public string? Sexe { get; }

    /// <summary>Ajoutés le 2026-10-02 (RAPPORT.md §39.16) : nécessaires pour
    /// préremplir la modale "Modifier l'élève" — jusqu'alors capturés à la
    /// création mais jamais relus nulle part côté Liste/Fiche.</summary>
    public string? LieuNaissance { get; }
    public string? EtablissementPrecedent { get; }
    public string? PhotoNomFichier { get; }

    /// <summary>Adresse de résidence (texte libre, facultative) — ajoutée le 2026-10-15 (RAPPORT.md §106).</summary>
    public string? Adresse { get; }

    /// <summary>Initiales affichées dans l'avatar, calculées à partir du prénom et du nom.</summary>
    public string Initiales { get; }

    /// <summary>0 à 3 — pilote la teinte d'avatar (voir TeinteAvatar), jamais
    /// une donnée métier, purement décoratif.</summary>
    public int TeinteIndex { get; }

    public bool EstTeinte0 => TeinteIndex == 0;
    public bool EstTeinte1 => TeinteIndex == 1;
    public bool EstTeinte2 => TeinteIndex == 2;
    public bool EstTeinte3 => TeinteIndex == 3;

    public string Matricule { get; }
    public bool Actif { get; }

    public string StatutLibelle => Actif ? "Actif" : "Inactif";
    public bool EstActif => Actif;
    public bool EstInactif => !Actif;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    /// <summary>Vrai pendant l'appel réseau de <see cref="ElevesListeViewModel.ReactiverCommand"/>
    /// pour CETTE ligne — pilote le basculement bouton "Réactiver" / spinner
    /// dans le bloc "Élèves archivés récemment".</summary>
    [ObservableProperty]
    public partial bool EstEnCoursDeReactivation { get; set; }

    public EleveLigne(
        Guid id, string prenom, string nom, string matricule, bool actif, DateTime dateNaissance = default, string? sexe = null,
        string? lieuNaissance = null, string? etablissementPrecedent = null, string? photoNomFichier = null, string? adresse = null)
    {
        Id = id;
        Prenom = prenom;
        NomFamille = nom;
        Nom = $"{prenom} {nom}";
        Initiales = CalculerInitiales(prenom, nom);
        TeinteIndex = TeinteAvatar.IndexPourNom(Nom);
        Matricule = matricule;
        Actif = actif;
        DateNaissance = dateNaissance;
        Sexe = sexe;
        LieuNaissance = lieuNaissance;
        EtablissementPrecedent = etablissementPrecedent;
        PhotoNomFichier = photoNomFichier;
        Adresse = adresse;
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
