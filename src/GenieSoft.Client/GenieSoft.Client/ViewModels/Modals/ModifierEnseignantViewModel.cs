using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier un enseignant" (2026-09-20, même gabarit que
/// ModifierClasseView) : édite les champs réellement mutables d'un
/// enseignant (Prénom, Nom, Statut, Sexe, Téléphone, Qualification,
/// Spécialité, via PUT /api/enseignants/{id}). Le statut Actif/Inactif n'est
/// PAS éditable ici — voir EnseignantsListeViewModel.DesactiverAsync/
/// ActiverAsync, action dédiée et distincte d'une simple modification de
/// profil (même distinction que Classe.Modifier côté domaine). Email et
/// matières enseignées (2026-10-04) ne sont pas encore édités par CETTE
/// modale (seule "Nouvel enseignant" les saisit) : round-trip inchangé
/// (Email renvoyé tel quel, MatiereIds: null signale au serveur de ne pas y
/// toucher) — ne les écrase jamais silencieusement.
/// </summary>
public sealed partial class ModifierEnseignantViewModel : ModalViewModelBase<bool>
{
    private readonly EnseignantLigne _enseignant;
    private readonly IEnseignantRepository _serviceEnseignants;

    public IReadOnlyList<StatutEnseignantApiDto> StatutsDisponibles { get; }

    [ObservableProperty]
    public partial string Prenom { get; set; }

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial StatutEnseignantApiDto? StatutSelectionne { get; set; }

    [ObservableProperty]
    public partial string? StatutErreur { get; set; }

    [ObservableProperty]
    public partial string Sexe { get; set; }

    [ObservableProperty]
    public partial string Telephone { get; set; }

    [ObservableProperty]
    public partial string Qualification { get; set; }

    [ObservableProperty]
    public partial string Specialite { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public ModifierEnseignantViewModel(
        EnseignantLigne enseignant, IReadOnlyList<StatutEnseignantApiDto> statutsDisponibles, IEnseignantRepository serviceEnseignants)
    {
        _enseignant = enseignant;
        _serviceEnseignants = serviceEnseignants;
        StatutsDisponibles = statutsDisponibles;

        Prenom = enseignant.Prenom;
        Nom = enseignant.NomFamille;
        StatutSelectionne = statutsDisponibles.FirstOrDefault(s => s.Id == enseignant.StatutEnseignantId);
        Sexe = enseignant.Sexe ?? string.Empty;
        Telephone = enseignant.Telephone ?? string.Empty;
        Qualification = enseignant.Qualification ?? string.Empty;
        Specialite = enseignant.Specialite ?? string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        StatutErreur = StatutSelectionne is null ? "Le statut est obligatoire." : null;

        if (PrenomErreur is not null || NomErreur is not null || StatutErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEnseignants.ModifierEnseignantAsync(
                _enseignant.Id,
                new ModifierEnseignantApiRequest(
                    Prenom, Nom, StatutSelectionne!.Id,
                    string.IsNullOrWhiteSpace(Sexe) ? null : Sexe,
                    string.IsNullOrWhiteSpace(Telephone) ? null : Telephone,
                    string.IsNullOrWhiteSpace(Qualification) ? null : Qualification,
                    string.IsNullOrWhiteSpace(Specialite) ? null : Specialite,
                    _enseignant.Email, MatiereIds: null),
                CancellationToken.None);

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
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

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
