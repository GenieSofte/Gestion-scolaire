using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Une ligne de l'onglet "Dépenses" de FinancesView — audit équipe pluridisciplinaire
/// dédié à l'interface principale du module Finances (RAPPORT.md) : trace l'argent qui sort
/// (factures d'eau, d'électricité, travaux…), jusqu'ici absent de ce module.</summary>
public partial class DepenseLigne : ObservableObject
{
    public Guid Id { get; }
    public DateTime DateDepense { get; }
    public string CategorieNom { get; }
    public string Fournisseur { get; }
    public string ModePaiementLibelle { get; }
    public decimal Montant { get; }
    public string? ReferenceFacture { get; }
    public string? Description { get; }
    public bool Annulee { get; }
    public string? MotifAnnulation { get; }

    public string DateAffichee => DateDepense.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"));
    public string MontantAffiche => $"{FormaterFcfa(Montant)} FCFA";
    public string StatutLibelle => Annulee ? "Annulée" : "Enregistrée";

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public DepenseLigne(
        Guid id, DateTime dateDepense, string categorieNom, string fournisseur, string modePaiementLibelle,
        decimal montant, string? referenceFacture, string? description, bool annulee, string? motifAnnulation)
    {
        Id = id;
        DateDepense = dateDepense;
        CategorieNom = categorieNom;
        Fournisseur = fournisseur;
        ModePaiementLibelle = modePaiementLibelle;
        Montant = montant;
        ReferenceFacture = referenceFacture;
        Description = description;
        Annulee = annulee;
        MotifAnnulation = motifAnnulation;
    }

    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
