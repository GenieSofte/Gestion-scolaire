using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Une ligne de la liste des élèves, construite à partir de l'Api réelle
/// (GET /api/eleves). Ne porte que les champs que l'Api fournit aujourd'hui
/// (nom, matricule, actif/inactif) — les colonnes de la maquette d'origine
/// (classe, tuteur, statut de paiement, dernière activité) ont été retirées :
/// aucun endpoint ne les fournit encore (voir backend/README.md, EleveDto).
/// </summary>
public partial class EleveLigne : ObservableObject
{
    public Guid Id { get; }
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar, calculées à partir du prénom et du nom.</summary>
    public string Initiales { get; }

    public string Matricule { get; }
    public bool Actif { get; }

    public string StatutLibelle => Actif ? "Actif" : "Inactif";
    public bool EstActif => Actif;
    public bool EstInactif => !Actif;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public EleveLigne(Guid id, string prenom, string nom, string matricule, bool actif)
    {
        Id = id;
        Nom = $"{prenom} {nom}";
        Initiales = CalculerInitiales(prenom, nom);
        Matricule = matricule;
        Actif = actif;
    }

    private static string CalculerInitiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }
}
