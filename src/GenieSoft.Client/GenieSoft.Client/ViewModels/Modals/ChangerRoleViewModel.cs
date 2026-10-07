using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Modale "Changer de rôle" (audit RBAC, 2026-10-07) — une ComboBox plutôt que la carte à 10
/// cases retirée le 2026-10-06 : un utilisateur n'a qu'un seul rôle à la fois, le changement remplace
/// l'ancien plutôt que de le cumuler (voir AssignerRoleUtilisateurHandler). Même gabarit que
/// AnnulerDepenseView (ModalW, champ + Confirmer/Annuler).</summary>
public sealed partial class ChangerRoleViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _utilisateurId;
    private readonly IUtilisateurRepository _serviceUtilisateurs;
    private readonly IRoleRepository _serviceRoles;

    public string Recapitulatif { get; }

    public ObservableCollection<RoleApiDto> RolesDisponibles { get; } = [];

    [ObservableProperty]
    public partial RoleApiDto? RoleSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurRole { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ChangerRoleViewModel(Guid utilisateurId, string nomAffiche, Guid? roleActuelId, IUtilisateurRepository serviceUtilisateurs, IRoleRepository serviceRoles)
    {
        _utilisateurId = utilisateurId;
        _serviceUtilisateurs = serviceUtilisateurs;
        _serviceRoles = serviceRoles;
        Recapitulatif = $"Le nouveau rôle remplace immédiatement celui de {nomAffiche}.";

        _ = ChargerRolesAsync(roleActuelId);
    }

    private async Task ChargerRolesAsync(Guid? roleActuelId)
    {
        try
        {
            var roles = await _serviceRoles.ObtenirRolesAsync(CancellationToken.None);
            RolesDisponibles.Clear();
            foreach (var role in roles.OrderBy(r => r.Nom)) RolesDisponibles.Add(role);

            if (roleActuelId is { } id)
                RoleSelectionne = RolesDisponibles.FirstOrDefault(r => r.Id == id);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        ErreurRole = RoleSelectionne is null ? "Le rôle est obligatoire." : null;
        if (ErreurRole is not null) return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceUtilisateurs.AssignerRoleAsync(_utilisateurId, RoleSelectionne!.Id, CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private bool PeutConfirmer => !EstEnCours;

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
