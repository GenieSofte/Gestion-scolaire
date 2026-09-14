using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Une ligne de l'onglet "Faire l'appel", construite à partir d'un élève
/// réellement inscrit (GET /api/inscriptions) dans la classe et à la date
/// choisies. Si une présence existe déjà pour cet élève à cette date
/// (GET /api/presences), <see cref="Statut"/> est préchargé avec sa vraie
/// valeur et <see cref="ExisteDejaEnBase"/> passe à vrai : "Enregistrer
/// l'appel" (PresencesViewModel.EnregistrerAppel) n'envoie alors PAS de
/// nouvelle requête pour cet élève, pour éviter les doublons (Api sans
/// contrainte d'unicité côté serveur).
///
/// Le groupe de 3 boutons Présent/Absent/Retard reste une simple bascule
/// d'état LOCAL (même mécanisme que la maquette d'origine) : seul le clic
/// sur "Enregistrer l'appel" envoie réellement les données au serveur.
/// </summary>
public partial class AppelLigne : ObservableObject
{
    public Guid EleveId { get; }

    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }

    /// <summary>"present"/"absent"/"retard" — voir DefinirPresenceCommand.</summary>
    [ObservableProperty]
    public partial string Statut { get; set; }

    /// <summary>Vrai si une présence existe déjà en base pour cet élève à la
    /// date choisie (préchargée depuis GET /api/presences) : dans ce cas,
    /// "Enregistrer l'appel" ignore cette ligne plutôt que de créer un
    /// doublon.</summary>
    public bool ExisteDejaEnBase { get; }

    public bool EstPresent => Statut == "present";
    public bool EstAbsent => Statut == "absent";
    public bool EstRetard => Statut == "retard";

    partial void OnStatutChanged(string value)
    {
        OnPropertyChanged(nameof(EstPresent));
        OnPropertyChanged(nameof(EstAbsent));
        OnPropertyChanged(nameof(EstRetard));
    }

    [RelayCommand]
    private void DefinirPresence(string statut) => Statut = statut;

    public AppelLigne(Guid eleveId, string nom, string initiales, string matricule, string statut, bool existeDejaEnBase)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Statut = statut;
        ExisteDejaEnBase = existeDejaEnBase;
    }
}
