using System;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Examens;

/// <summary>
/// Une ligne réelle de la carte "Candidats" d'un onglet (BEPC ou
/// Baccalauréat), construite depuis GET /api/sessions-examen/{id}/candidats
/// croisé avec les élèves/classes de l'établissement. Réécrite le 2026-09-21
/// (rebranchement de ExamensView) : contrairement à la première transcription
/// (record positionnel purement littéral, aucune donnée mutable), les boutons
/// "Admis(e)"/"Ajourné(e)" sont désormais réellement actionnables tant que la
/// session est à l'étape Convoqués — voir SessionExamenPanneauViewModel.
/// </summary>
public partial class CandidatExamenLigne : ObservableObject
{
    public Guid Id { get; }
    public Guid SessionId { get; }
    public Guid EleveId { get; }
    public Guid ClasseId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }
    public string Classe { get; }

    [ObservableProperty]
    public partial ResultatExamenApi Resultat { get; set; }

    public bool EstAdmis => Resultat == ResultatExamenApi.Admis;
    public bool EstAjourne => Resultat == ResultatExamenApi.Ajourne;

    partial void OnResultatChanged(ResultatExamenApi value)
    {
        OnPropertyChanged(nameof(EstAdmis));
        OnPropertyChanged(nameof(EstAjourne));
    }

    public CandidatExamenLigne(Guid id, Guid sessionId, Guid eleveId, Guid classeId, string nom, string initiales, string matricule, string classe, ResultatExamenApi resultat)
    {
        Id = id;
        SessionId = sessionId;
        EleveId = eleveId;
        ClasseId = classeId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        Resultat = resultat;
    }
}
