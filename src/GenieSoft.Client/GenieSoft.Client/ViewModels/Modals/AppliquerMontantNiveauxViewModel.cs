using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale « Appliquer à tous les niveaux » (RAPPORT.md §100, Phase 1) : un même montant pour un type de frais sur une période, enregistré pour
/// chaque niveau qui n'a pas encore de tarif. Les niveaux déjà renseignés ne sont JAMAIS touchés — l'écran le dit. Remplace l'ancienne grille
/// « tous niveaux », repli silencieux qui masquait les niveaux sans tarif : ici, le tarif de chaque niveau est écrit et visible dans la matrice.
/// Résultat : le montant saisi, ou <see langword="null"/> si l'utilisateur annule.</summary>
public sealed partial class AppliquerMontantNiveauxViewModel : ModalViewModelBase<decimal?>
{
    public AppliquerMontantNiveauxViewModel(string typeNom, string periodeNom, int niveauxConcernes, int niveauxDejaRenseignes)
    {
        TypeNom = typeNom;
        PeriodeNom = periodeNom;
        NiveauxConcernes = niveauxConcernes;
        NiveauxDejaRenseignes = niveauxDejaRenseignes;
    }

    public string TypeNom { get; }

    public string PeriodeNom { get; }

    public int NiveauxConcernes { get; }

    public int NiveauxDejaRenseignes { get; }

    public string Resume
    {
        get
        {
            var concernes = $"{NiveauxConcernes} niveau{(NiveauxConcernes > 1 ? "x" : string.Empty)} sans tarif";
            var deja = NiveauxDejaRenseignes switch
            {
                0 => string.Empty,
                1 => " Le niveau déjà renseigné ne sera pas modifié.",
                _ => $" Les {NiveauxDejaRenseignes} niveaux déjà renseignés ne seront pas modifiés.",
            };
            return $"Le montant sera enregistré pour {concernes} : « {TypeNom} » — {PeriodeNom}.{deja}";
        }
    }

    [ObservableProperty]
    public partial string Montant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MontantErreur { get; set; }

    [ObservableProperty]
    public partial string? MontantAvertissement { get; set; }

    partial void OnMontantChanged(string value)
    {
        MontantErreur = null;
        MontantAvertissement = MontantsFcfa.TryAnalyser(value, out var montant) ? ReglesTarif.ValiderMontant(montant).Avertissement(ReglesTarif.ChampMontant) : null;
    }

    [RelayCommand]
    private void Appliquer()
    {
        decimal? lu = MontantsFcfa.TryAnalyser(Montant, out var montant) ? montant : null;
        var verdict = ReglesTarif.ValiderMontant(lu);
        if (!verdict.EstValide)
        {
            MontantErreur = verdict.Erreur(ReglesTarif.ChampMontant);
            return;
        }

        Fermer(lu);
    }

    [RelayCommand]
    private void Annuler() => Fermer(null);
}
