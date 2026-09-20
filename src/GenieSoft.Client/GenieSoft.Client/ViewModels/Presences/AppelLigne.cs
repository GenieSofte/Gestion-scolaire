using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Une ligne de l'onglet "Faire l'appel", construite à partir d'un élève
/// réellement inscrit (GET /api/inscriptions) dans la classe et à la date
/// choisies. Si une présence existe déjà pour cet élève à cette date
/// (GET /api/presences), <see cref="Statut"/> et <see cref="MotifSelectionne"/>
/// sont préchargés avec leurs vraies valeurs et <see cref="PresenceId"/> est
/// renseigné : "Enregistrer l'appel" (PresencesViewModel.EnregistrerAppel)
/// modifie alors réellement cette présence au lieu d'en créer une nouvelle
/// (correction du 2026-09-20 : reboucler Présent/Absent/Retard sur une ligne
/// déjà enregistrée changeait l'affichage sans jamais rien envoyer).
///
/// Le groupe de 3 boutons Présent/Absent/Retard et le sélecteur de motif
/// restent une simple bascule d'état LOCAL : seul le clic sur "Enregistrer
/// l'appel" envoie réellement les données au serveur.
/// </summary>
public partial class AppelLigne : ObservableObject
{
    public Guid EleveId { get; }

    /// <summary>Identifiant de la présence déjà enregistrée pour cet élève à
    /// cette date, si elle existe — voir la remarque de tête.</summary>
    public Guid? PresenceId { get; }

    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }

    public IReadOnlyList<MotifAbsenceApiDto> MotifsDisponibles { get; }

    /// <summary>"present"/"absent"/"retard" — voir DefinirPresenceCommand.</summary>
    [ObservableProperty]
    public partial string Statut { get; set; }

    [ObservableProperty]
    public partial MotifAbsenceApiDto? MotifSelectionne { get; set; }

    /// <summary>Vrai si une présence existe déjà en base pour cet élève à la
    /// date choisie (préchargée depuis GET /api/presences).</summary>
    public bool ExisteDejaEnBase { get; }

    public bool EstPresent => Statut == "present";
    public bool EstAbsent => Statut == "absent";
    public bool EstRetard => Statut == "retard";

    partial void OnStatutChanged(string value)
    {
        OnPropertyChanged(nameof(EstPresent));
        OnPropertyChanged(nameof(EstAbsent));
        OnPropertyChanged(nameof(EstRetard));
        if (!EstAbsent) MotifSelectionne = null;
    }

    [RelayCommand]
    private void DefinirPresence(string statut) => Statut = statut;

    public AppelLigne(
        Guid eleveId, string nom, string initiales, string matricule, string statut, bool existeDejaEnBase,
        Guid? presenceId, IReadOnlyList<MotifAbsenceApiDto> motifsDisponibles, MotifAbsenceApiDto? motifSelectionne)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Statut = statut;
        ExisteDejaEnBase = existeDejaEnBase;
        PresenceId = presenceId;
        MotifsDisponibles = motifsDisponibles;
        MotifSelectionne = motifSelectionne;
    }
}
