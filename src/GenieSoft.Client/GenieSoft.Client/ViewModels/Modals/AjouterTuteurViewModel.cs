using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Ajouter un tuteur" (2026-09-21, refonte Élèves validée) —
/// eleves-fiche.html:338-376 (#modal-tuteur), une seule vraie modale du
/// prototype pour cet écran. Combine 2 appels Api réels, l'un après l'autre
/// à l'enregistrement : POST /api/tuteurs (crée le tuteur — l'Api n'a pas de
/// notion de tuteur "existant à réutiliser" exposée par cet écran, chaque
/// ajout en crée un nouveau, même choix que le prototype qui n'a qu'un champ
/// "Nom complet" sans sélecteur) puis POST /api/eleves-tuteurs (l'associe à
/// l'élève consulté). "Nom complet" du prototype est scindé en Prénom/Nom
/// (cohérent avec Enseignant/Élève ailleurs dans ce projet, pas avec le
/// champ unique de la maquette). "Email" du prototype est retiré : TuteurDto
/// ne porte aucun champ Email côté backend (collapse honnête, même
/// raisonnement que les champs retirés des modales Enseignant/Classe).
/// "Responsable du paiement" (EstPayeur) et "Contact d'urgence"
/// (ContactUrgence, propre à la relation élève-tuteur) sont réels mais
/// absents du prototype — ajoutés car l'Api les expose et les rendre
/// éditables coûte 2 cases à cocher.
/// </summary>
public sealed partial class AjouterTuteurViewModel : ModalViewModelBase<bool>
{
    private readonly Guid _eleveId;
    private readonly ITuteurRepository _serviceTuteurs;
    private readonly IEleveTuteurRepository _serviceElevesTuteurs;

    [ObservableProperty]
    public partial string Prenom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PrenomErreur { get; set; }

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string LienParente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TelephonePrincipal { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? TelephonePrincipalErreur { get; set; }

    [ObservableProperty]
    public partial string TelephoneSecondaire { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstPayeur { get; set; }

    [ObservableProperty]
    public partial bool ContactUrgence { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public AjouterTuteurViewModel(Guid eleveId, ITuteurRepository serviceTuteurs, IEleveTuteurRepository serviceElevesTuteurs)
    {
        _eleveId = eleveId;
        _serviceTuteurs = serviceTuteurs;
        _serviceElevesTuteurs = serviceElevesTuteurs;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        PrenomErreur = string.IsNullOrWhiteSpace(Prenom) ? "Le prénom est obligatoire." : null;
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom est obligatoire." : null;
        TelephonePrincipalErreur = string.IsNullOrWhiteSpace(TelephonePrincipal) ? "Le téléphone est obligatoire." : null;

        if (PrenomErreur is not null || NomErreur is not null || TelephonePrincipalErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var tuteurId = await _serviceTuteurs.CreerTuteurAsync(
                new CreerTuteurApiRequest(
                    Prenom, Nom, TelephonePrincipal,
                    string.IsNullOrWhiteSpace(LienParente) ? null : LienParente,
                    string.IsNullOrWhiteSpace(TelephoneSecondaire) ? null : TelephoneSecondaire,
                    EstPayeur),
                CancellationToken.None);

            await _serviceElevesTuteurs.CreerEleveTuteurAsync(
                new CreerEleveTuteurApiRequest(_eleveId, tuteurId, ContactUrgence, OrdrePriorite: null),
                CancellationToken.None);

            Fermer(true);
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or GenieSoft.Domain.Exceptions.DomainException)
        {
            // DomainException couvre notamment le refus de GardeDroits (tuteur.creer/eleve_tuteur.creer) —
            // balayage du 2026-10-24 après le même bug constaté sur ModifierEleveViewModel.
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
