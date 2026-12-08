using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// Alimente AmorcageView : outil de provisionnement interne GénieSchool (jamais
/// une auto-inscription publique — l'Api exige la clé secrète d'amorçage,
/// voir AmorcageController). Contrairement à ConnexionViewModel, un succès ne
/// déclenche PAS de connexion automatique ni de redirection : ce poste est
/// configuré pour un seul établissement fixe, chargé une seule fois au
/// démarrage (voir ConfigurationClient) — l'établissement tout juste créé ne
/// peut donc être utilisable qu'après avoir écrit le rattachement du poste (ConfigurationClient)
/// et redémarré l'application. Le pays vient du référentiel (RAPPORT.md §127.10),
/// lu avec la même clé que l'amorçage : aucun pays n'est écrit en dur, et
/// aucun n'est présélectionné quand il y en a plusieurs, car il fixe les
/// mentions officielles de l'école.
/// </summary>
public partial class AmorcageViewModel : ViewModelBase
{
    private readonly IAmorcageRepository _serviceAmorcage;
    private readonly string? _dossierDonnees;

    public AmorcageViewModel() : this(new ServiceAmorcage())
    {
    }

    /// <param name="dossierDonnees">Dossier où écrire « poste.json » ; null = le vrai dossier du poste (les tests en donnent un jetable).</param>
    public AmorcageViewModel(IAmorcageRepository serviceAmorcage, string? dossierDonnees = null)
    {
        _serviceAmorcage = serviceAmorcage;
        _dossierDonnees = dossierDonnees;
    }

    [ObservableProperty]
    public partial string CleAmorcage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CleAmorcageErreur { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<PaysAmorcageApiDto> Pays { get; set; } = [];

    [ObservableProperty]
    public partial PaysAmorcageApiDto? PaysSelectionne { get; set; }

    [ObservableProperty]
    public partial string? PaysErreur { get; set; }

    [ObservableProperty]
    public partial string? PaysAide { get; set; } = "Saisissez la clé d'amorçage, puis chargez la liste des pays.";

    [ObservableProperty]
    public partial bool ChargementPays { get; set; }

    partial void OnPaysSelectionneChanged(PaysAmorcageApiDto? value)
    {
        if (value is not null) PaysErreur = null;
    }

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomEtablissementErreur { get; set; }

    [ObservableProperty]
    public partial bool SecteurEstPublic { get; set; } = true;

    [RelayCommand]
    private void DefinirSecteurPublic() => SecteurEstPublic = true;

    [RelayCommand]
    private void DefinirSecteurPrive() => SecteurEstPublic = false;

    [ObservableProperty]
    public partial string NomCompletAdmin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomCompletAdminErreur { get; set; }

    [ObservableProperty]
    public partial string NomUtilisateurAdmin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomUtilisateurAdminErreur { get; set; }

    [ObservableProperty]
    public partial string MotDePasseAdmin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MotDePasseAdminErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmationMotDePasseAdmin { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ConfirmationMotDePasseAdminErreur { get; set; }

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial bool EnCours { get; set; }

    [ObservableProperty]
    public partial bool ErreurVisible { get; set; }

    [ObservableProperty]
    public partial string ErreurMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? MessageSucces { get; set; }

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    [RelayCommand]
    private async Task ChargerPays()
    {
        PaysErreur = null;
        PaysAide = null;
        if (string.IsNullOrWhiteSpace(CleAmorcage))
        {
            CleAmorcageErreur = "Saisissez la clé d'amorçage pour afficher la liste des pays.";
            return;
        }

        CleAmorcageErreur = null;
        ChargementPays = true;
        try
        {
            var liste = await _serviceAmorcage.ObtenirPaysAsync(CleAmorcage, CancellationToken.None);
            var codeChoisi = PaysSelectionne?.Code;
            Pays = liste;
            PaysSelectionne = liste.Count == 1 ? liste[0] : liste.FirstOrDefault(p => p.Code == codeChoisi);

            if (liste.Count == 0)
                PaysErreur = "Aucun pays n'est encore enregistré dans le référentiel : ajoutez-le depuis le tableau de bord GénieSchool, puis rechargez la liste.";
            else
                PaysAide = liste.Count == 1
                    ? "Un seul pays dans le référentiel : il est choisi d'office."
                    : $"{liste.Count} pays disponibles : choisissez celui de l'établissement.";
        }
        catch (AmorcageEchoueException ex)
        {
            PaysErreur = ex.Message;
        }
        finally
        {
            ChargementPays = false;
        }
    }

    [RelayCommand]
    private async Task Amorcer()
    {
        ErreurVisible = false;
        MessageSucces = null;

        CleAmorcageErreur = string.IsNullOrWhiteSpace(CleAmorcage) ? "Saisissez la clé d'amorçage." : null;
        PaysErreur = PaysSelectionne is not null ? null
            : Pays.Count == 0 ? "Chargez la liste des pays avec la clé d'amorçage, puis choisissez le pays de l'établissement."
            : "Choisissez le pays de l'établissement dans la liste.";
        NomEtablissementErreur = string.IsNullOrWhiteSpace(NomEtablissement) ? "Saisissez le nom de l'établissement." : null;
        NomCompletAdminErreur = string.IsNullOrWhiteSpace(NomCompletAdmin) ? "Saisissez le nom complet de l'administrateur." : null;
        NomUtilisateurAdminErreur = string.IsNullOrWhiteSpace(NomUtilisateurAdmin) ? "Saisissez un nom d'utilisateur." : null;
        // Règle partagée (RAPPORT.md §102, lot 1A) : la même que le changement de mot de passe et la première connexion.
        MotDePasseAdminErreur = ReglesMotDePasse.Valider(MotDePasseAdmin, null, NomUtilisateurAdmin, "Le mot de passe").Erreur(ReglesMotDePasse.ChampNouveau);
        ConfirmationMotDePasseAdminErreur = ConfirmationMotDePasseAdmin != MotDePasseAdmin ? "Les mots de passe ne correspondent pas." : null;

        if (CleAmorcageErreur is not null || PaysErreur is not null || NomEtablissementErreur is not null || NomCompletAdminErreur is not null
            || NomUtilisateurAdminErreur is not null || MotDePasseAdminErreur is not null || ConfirmationMotDePasseAdminErreur is not null)
            return;

        var pays = PaysSelectionne!;
        EnCours = true;
        try
        {
            var secteur = SecteurEstPublic ? SecteurApi.Public : SecteurApi.Prive;
            var resultat = await _serviceAmorcage.AmorcerEtablissementAsync(
                CleAmorcage,
                new AmorcerEtablissementApiRequest(pays.Code, NomEtablissement, secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin),
                CancellationToken.None);

            ConfigurationClient.EnregistrerRattachement(_dossierDonnees ?? GenieSoft.Client.Data.DossierDonneesLocal.Resoudre(), resultat.EtablissementId);
            MessageSucces = $"Établissement « {NomEtablissement} » ({pays.Nom}) créé. Redémarrez l'application pour vous connecter.";
        }
        catch (AmorcageEchoueException ex)
        {
            ErreurMessage = ex.Message;
            ErreurVisible = true;
        }
        finally
        {
            EnCours = false;
        }
    }
}
