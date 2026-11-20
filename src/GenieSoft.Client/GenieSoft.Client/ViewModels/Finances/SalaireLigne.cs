using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Une ligne de l'onglet Salaires, prête à afficher (spec 2026-11-03).</summary>
public sealed class SalaireLigne
{
    public LigneSalaire Ligne { get; }

    public string Nom => Ligne.Nom;

    public string PrevuAffiche => Ligne.Remuneration switch
    {
        null => "—", // l'état « Sans salaire prévu » le dit déjà, en badge (RAPPORT.md §157)
        { Mode: ModeRemuneration.Horaire } r => $"{Fcfa(r.Montant)}/h",
        { } r => Fcfa(r.Montant),
    };

    public string PayeAffiche => Fcfa(Ligne.Paye);

    public string ResteAffiche => Ligne.Reste switch
    {
        null => string.Empty,
        < 0 and var trop => $"Trop payé : {Fcfa(-trop)}",
        var reste => Fcfa(reste.Value),
    };

    public string EtatAffiche => Ligne.Etat switch
    {
        EtatSalaire.Paye => "Payé",
        EtatSalaire.Partiel => "Partiel",
        EtatSalaire.TropPaye => "Trop payé",
        EtatSalaire.SansSalairePrevu => "Sans salaire prévu",
        _ => "Non payé",
    };

    public bool EstPaye => Ligne.Etat == EtatSalaire.Paye;
    public bool EstPartiel => Ligne.Etat == EtatSalaire.Partiel;
    public bool EstEnAlerte => Ligne.Etat is EtatSalaire.NonPaye or EtatSalaire.TropPaye;

    public SalaireLigne(LigneSalaire ligne) => Ligne = ligne;

    public static string Fcfa(decimal montant) => $"{PresentationFicheEleve.FormaterFcfa(montant)} FCFA";
}
