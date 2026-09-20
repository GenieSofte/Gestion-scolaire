using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du tableau de saisie — un élève réellement inscrit dans la
/// classe sélectionnée, avec une <see cref="NoteCelluleLigne"/> par
/// évaluation réelle de la colonne <see cref="EvaluationColonneLigne"/>
/// correspondante (même ordre, voir NotesViewModel.ChargerGrilleAsync).
///
/// <see cref="MoyenneValeur"/> reproduit EXACTEMENT la pondération par
/// coefficient d'évaluation que GenererSynthesesPeriodeHandler applique
/// côté serveur (corrigé le 2026-09-20) : une note absente compte pour 0,
/// une note renseignée est normalisée sur 20 puis pondérée par le
/// coefficient de son évaluation, une cellule vide (ni note ni absence) est
/// simplement exclue du calcul — pour que la moyenne affichée pendant la
/// saisie soit exactement celle qui sortira sur le bulletin.
/// </summary>
public partial class NoteEleveLigne : ObservableObject
{
    public Guid EleveId { get; }
    public string Nom { get; }
    public string Initiales { get; }
    public string Matricule { get; }

    public ObservableCollection<NoteCelluleLigne> Cellules { get; } = [];

    public decimal? MoyenneValeur
    {
        get
        {
            decimal sommePonderee = 0;
            decimal sommeCoefficients = 0;

            foreach (var cellule in Cellules)
            {
                decimal valeurNormalisee;
                if (cellule.EstAbsent)
                {
                    valeurNormalisee = 0m;
                }
                else if (cellule.Valeur is { } valeur)
                {
                    valeurNormalisee = valeur / cellule.NoteMaximaleEvaluation * 20m;
                }
                else
                {
                    continue;
                }

                sommePonderee += valeurNormalisee * cellule.CoefficientEvaluation;
                sommeCoefficients += cellule.CoefficientEvaluation;
            }

            return sommeCoefficients > 0 ? sommePonderee / sommeCoefficients : null;
        }
    }

    public string Moyenne => MoyenneValeur is { } m
        ? m.ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',')
        : "—";

    public NoteEleveLigne(Guid eleveId, string nom, string initiales, string matricule, IEnumerable<NoteCelluleLigne> cellules)
    {
        EleveId = eleveId;
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;

        foreach (var cellule in cellules)
        {
            cellule.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(NoteCelluleLigne.Valeur) or nameof(NoteCelluleLigne.EstAbsent))
                {
                    OnPropertyChanged(nameof(MoyenneValeur));
                    OnPropertyChanged(nameof(Moyenne));
                }
            };
            Cellules.Add(cellule);
        }
    }
}
