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
/// peut donc être utilisable qu'après avoir réécrit "client.settings.json"
/// et redémarré l'application. Le seul pays disponible aujourd'hui (Niger,
/// code "NE") est un littéral, exactement comme le ComboBox Pays à une seule
/// entrée de ParametresView : aucun endpoint ne liste les pays côté client.
/// </summary>
public partial class AmorcageViewModel : ViewModelBase
{
    private const string CodePaysNiger = "NE";

    private readonly IAmorcageRepository _serviceAmorcage;

    public AmorcageViewModel() : this(new ServiceAmorcage())
    {
    }

    public AmorcageViewModel(IAmorcageRepository serviceAmorcage)
    {
        _serviceAmorcage = serviceAmorcage;
    }

    [ObservableProperty]
    public partial string CleAmorcage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CleAmorcageErreur { get; set; }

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
    private async Task Amorcer()
    {
        ErreurVisible = false;
        MessageSucces = null;

        CleAmorcageErreur = string.IsNullOrWhiteSpace(CleAmorcage) ? "Saisissez la clé d'amorçage." : null;
        NomEtablissementErreur = string.IsNullOrWhiteSpace(NomEtablissement) ? "Saisissez le nom de l'établissement." : null;
        NomCompletAdminErreur = string.IsNullOrWhiteSpace(NomCompletAdmin) ? "Saisissez le nom complet de l'administrateur." : null;
        NomUtilisateurAdminErreur = string.IsNullOrWhiteSpace(NomUtilisateurAdmin) ? "Saisissez un nom d'utilisateur." : null;
        // Règle partagée (RAPPORT.md §102, lot 1A) : la même que le changement de mot de passe et la première connexion.
        MotDePasseAdminErreur = ReglesMotDePasse.Valider(MotDePasseAdmin, null, NomUtilisateurAdmin, "Le mot de passe").Erreur(ReglesMotDePasse.ChampNouveau);
        ConfirmationMotDePasseAdminErreur = ConfirmationMotDePasseAdmin != MotDePasseAdmin ? "Les mots de passe ne correspondent pas." : null;

        if (CleAmorcageErreur is not null || NomEtablissementErreur is not null || NomCompletAdminErreur is not null
            || NomUtilisateurAdminErreur is not null || MotDePasseAdminErreur is not null || ConfirmationMotDePasseAdminErreur is not null)
            return;

        EnCours = true;
        try
        {
            var secteur = SecteurEstPublic ? SecteurApi.Public : SecteurApi.Prive;
            var resultat = await _serviceAmorcage.AmorcerEtablissementAsync(
                CleAmorcage,
                new AmorcerEtablissementApiRequest(CodePaysNiger, NomEtablissement, secteur, NomUtilisateurAdmin, MotDePasseAdmin, NomCompletAdmin),
                CancellationToken.None);

            ConfigurationClient.EcrireEtablissementId(resultat.EtablissementId);
            MessageSucces = $"Établissement « {NomEtablissement} » créé. Redémarrez l'application pour vous connecter.";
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
