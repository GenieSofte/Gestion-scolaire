using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Une ligne du registre des absences, construite à partir d'une présence
/// réelle (GET /api/presences, filtrée aux statuts Absent/Retard — voir le
/// commentaire de tête de PresencesViewModel), croisée avec les listes
/// Élèves et Classes déjà chargées pour résoudre les noms (PresenceApiDto ne
/// porte que EleveId/ClasseId bruts).
/// </summary>
public partial class AbsenceLigne : ObservableObject
{
    public Guid PresenceId { get; }

    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public string Date { get; }
    public StatutPresenceApi Type { get; }

    [ObservableProperty]
    public partial StatutJustificationApi Justification { get; set; }

    public string TypeLibelle => Type switch
    {
        StatutPresenceApi.Absent => "Absence",
        StatutPresenceApi.Retard => "Retard",
        _ => string.Empty,
    };

    public bool TypeEstAbsence => Type == StatutPresenceApi.Absent;
    public bool TypeEstRetard => Type == StatutPresenceApi.Retard;

    public string JustificationLibelle => Justification switch
    {
        StatutJustificationApi.EnAttente => "En attente",
        StatutJustificationApi.Justifiee => "Justifiée",
        StatutJustificationApi.NonJustifiee => "Non justifiée",
        _ => string.Empty,
    };

    public bool EstEnAttente => Justification == StatutJustificationApi.EnAttente;
    public bool EstJustifiee => Justification == StatutJustificationApi.Justifiee;
    public bool EstDelaiDepasse => Justification == StatutJustificationApi.NonJustifiee;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public AbsenceLigne(
        Guid presenceId, string nom, string initiales, string matricule, string classe, string date,
        StatutPresenceApi type, StatutJustificationApi justification)
    {
        PresenceId = presenceId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        Date = date;
        Type = type;
        Justification = justification;
    }

    partial void OnJustificationChanged(StatutJustificationApi value)
    {
        OnPropertyChanged(nameof(JustificationLibelle));
        OnPropertyChanged(nameof(EstEnAttente));
        OnPropertyChanged(nameof(EstJustifiee));
        OnPropertyChanged(nameof(EstDelaiDepasse));
    }
}
