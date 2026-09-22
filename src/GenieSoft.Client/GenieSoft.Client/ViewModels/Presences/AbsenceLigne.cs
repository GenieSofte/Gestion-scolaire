using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Presences;

/// <summary>
/// Une ligne du registre des absences, construite à partir d'une présence
/// réelle (GET /api/presences, filtrée aux statuts Absent/Retard — voir le
/// commentaire de tête de PresencesViewModel), croisée avec les listes
/// Élèves, Classes et Motifs d'absence déjà chargées pour résoudre les noms
/// (PresenceDto ne porte que des identifiants bruts).
///
/// "Non justifiée" (badge danger, "Délai dépassé") n'est PAS un statut que
/// quiconque positionne manuellement : la maquette (presences.html:428/444)
/// le présente comme un délai calculé depuis la date de l'absence, jamais
/// comme une action du menu de ligne. Or JustifierPresenceHandler ne peut
/// être appelé qu'avec Justifiee côté client (voir MarquerJustifiee) —
/// StatutJustificationApi.NonJustifiee n'est donc JAMAIS réellement
/// positionné en base : avant la correction du 2026-09-20, ce badge/cet état
/// étaient tout simplement inatteignables. <see cref="EstDelaiDepasse"/> est
/// donc calculé en direct depuis <see cref="DateAbsence"/> (délai de 7 jours
/// calendaires — aucune règle officielle communiquée, seuil par défaut
/// d'équipe, même politique que BulletinViewModel.CalculerMention).
/// </summary>
public partial class AbsenceLigne : ObservableObject
{
    /// <summary>Nombre de jours calendaires après lesquels une absence/retard
    /// encore "En attente" de justification passe à "Délai dépassé".</summary>
    public const int DelaiJoursJustification = 7;

    public Guid PresenceId { get; }

    /// <summary>L'élève complet (croisé depuis GET /api/eleves), conservé
    /// pour "Voir la fiche élève" (ContexteFicheEleve.Prochain attend un
    /// EleveLigne, reconstruit à la volée depuis ces mêmes champs — jamais
    /// stocké en double).</summary>
    public EleveApiDto Eleve { get; }

    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public DateTime DateAbsence { get; }
    public string Date { get; }
    public StatutPresenceApi Type { get; }
    public string? MotifLibelle { get; }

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
        StatutJustificationApi.Justifiee => "Justifiée",
        _ when EstDelaiDepasse => "Non justifiée",
        _ => "En attente",
    };

    public bool EstJustifiee => Justification == StatutJustificationApi.Justifiee;
    public bool EstDelaiDepasse => !EstJustifiee && (DateTime.Today - DateAbsence.Date).TotalDays > DelaiJoursJustification;
    public bool EstEnAttente => !EstJustifiee && !EstDelaiDepasse;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public AbsenceLigne(
        Guid presenceId, EleveApiDto eleve, string nom, string initiales, string matricule, string classe,
        DateTime dateAbsence, string date, StatutPresenceApi type, StatutJustificationApi justification, string? motifLibelle)
    {
        PresenceId = presenceId;
        Eleve = eleve;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        DateAbsence = dateAbsence;
        Date = date;
        Type = type;
        Justification = justification;
        MotifLibelle = motifLibelle;
    }

    partial void OnJustificationChanged(StatutJustificationApi value)
    {
        OnPropertyChanged(nameof(JustificationLibelle));
        OnPropertyChanged(nameof(EstEnAttente));
        OnPropertyChanged(nameof(EstJustifiee));
        OnPropertyChanged(nameof(EstDelaiDepasse));
    }
}
