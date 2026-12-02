using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>« Rouvrir pour correction » (RAPPORT.md §162) : motif obligatoire, mot de passe retapé, conséquences dites avant (bulletins).
/// Reste ouverte sur un mauvais mot de passe : le message s'affiche sur place et le champ est vidé.</summary>
public sealed partial class RouvrirEvaluationViewModel : ModalViewModelBase<bool>
{
    private readonly Func<string, string, CancellationToken, Task> _action;

    public RouvrirEvaluationViewModel(string nomEvaluation, string nomUtilisateur, int? bulletinsGeneres, Func<string, string, CancellationToken, Task> action)
    {
        _action = action;
        Titre = $"Rouvrir « {nomEvaluation} » pour correction ?";
        Utilisateur = nomUtilisateur;
        AvertissementBulletins = bulletinsGeneres switch
        {
            null => "Impossible de vérifier si des bulletins de cette classe existent déjà : s'il y en a, régénérez-les après la correction.",
            0 => null,
            1 => "1 bulletin de cette classe est déjà généré pour la période : régénérez-le après la correction.",
            _ => $"{bulletinsGeneres} bulletins de cette classe sont déjà générés pour la période : régénérez-les après la correction.",
        };
    }

    public string Titre { get; }

    public string Consigne =>
        "L'évaluation repasse en brouillon : ses notes redeviennent modifiables, puis elle devra être verrouillée de nouveau. " +
        "Le motif, votre nom et chaque note corrigée (ancienne et nouvelle valeur) restent au journal d'audit.";

    /// <summary>Le compte dont le mot de passe est demandé : celui de la session, jamais un autre.</summary>
    public string Utilisateur { get; }

    public string? AvertissementBulletins { get; }

    public bool ABulletins => AvertissementBulletins is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErreurMotif))]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial string Motif { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutConfirmer))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    /// <summary>Dit sous le champ, seulement une fois que quelque chose est écrit (pas de rouge sur un champ vierge).</summary>
    public string? ErreurMotif => string.IsNullOrWhiteSpace(Motif)
        ? null
        : ReglesEvaluation.ValiderMotifReouverture(Motif).Erreur(ReglesEvaluation.ChampMotif);

    public bool PeutConfirmer => !EstEnCours && MotDePasse.Length > 0 && ReglesEvaluation.ValiderMotifReouverture(Motif).EstValide;

    [RelayCommand]
    private async Task ConfirmerAsync()
    {
        if (!PeutConfirmer) return;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _action(MotDePasse, Motif, CancellationToken.None);
            MotDePasse = string.Empty;
            Fermer(true);
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            MessageErreur = ex.Message;
            MotDePasse = string.Empty;
        }
        catch (Exception)
        {
            MessageErreur = "La réouverture n'a pas abouti. L'évaluation reste verrouillée. Réessayez.";
            MotDePasse = string.Empty;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler()
    {
        if (EstEnCours) return;
        MotDePasse = string.Empty;
        Fermer(false);
    }
}
