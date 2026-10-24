using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Un code numéroté de la série, tel qu'affiché et imprimé.</summary>
public sealed record LigneCodeSecours(int Numero, string Code);

/// <summary>
/// « Générer de nouveaux codes de secours » (mot de passe oublié, lot 2), en deux temps :
/// <list type="number">
/// <item>l'administrateur confirme avec son mot de passe (une nouvelle série annule l'ancienne) ;</item>
/// <item>les 10 codes s'affichent UNE seule fois : copier, enregistrer en PDF, imprimer — puis « Terminer », possible seulement après avoir coché
/// « j'ai rangé ces codes en lieu sûr ». Pas de « Annuler » à ce stade : la série est déjà en place, fermer sans la garder la perdrait.</item>
/// </list>
/// Le presse-papiers, l'enregistrement et l'impression dépendent de la plateforme : la vue les fait, puis le signale ici (<see cref="SignalerCopie"/>…).
/// Rend vrai si une série a été générée et la fenêtre terminée.
/// </summary>
public sealed partial class GenererCodesSecoursViewModel : ModalViewModelBase<bool>
{
    private readonly IServiceCodesSecours _service;

    public GenererCodesSecoursViewModel(IServiceCodesSecours service, string? identifiant = null, string? nomEtablissement = null)
    {
        _service = service;
        Identifiant = identifiant;
        NomEtablissement = nomEtablissement;
    }

    /// <summary>Repris sur la feuille imprimée, pour savoir à quel compte elle se rapporte.</summary>
    public string? Identifiant { get; }

    public string? NomEtablissement { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstEtapeConfirmation))]
    public partial bool EstEtapeCodes { get; set; }

    public bool EstEtapeConfirmation => !EstEtapeCodes;

    [ObservableProperty]
    public partial string MotDePasseActuel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ErreurMotDePasse { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenererCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<LigneCodeSecours> Codes { get; set; } = [];

    [ObservableProperty]
    public partial DateTime? GenereLe { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TerminerCommand))]
    public partial bool CodesRanges { get; set; }

    /// <summary>Retour de la dernière action (copie, enregistrement, impression) : succès…</summary>
    [ObservableProperty]
    public partial string? MessageAction { get; set; }

    /// <summary>… ou échec, avec ce qu'il faut faire.</summary>
    [ObservableProperty]
    public partial string? MessageEchecAction { get; set; }

    /// <summary>Texte copié dans le presse-papiers : un code numéroté par ligne, précédé du compte concerné.</summary>
    public string TexteACopier =>
        $"Codes de secours GénieSchool{(Identifiant is null ? string.Empty : $" — {Identifiant}")}{Environment.NewLine}"
        + string.Join(Environment.NewLine, Codes.Select(c => $"{c.Numero,2}. {c.Code}"));

    partial void OnMotDePasseActuelChanged(string value) => ErreurMotDePasse = null;

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    [RelayCommand(CanExecute = nameof(PeutGenerer))]
    private async Task GenererAsync()
    {
        MessageErreur = null;
        if (string.IsNullOrWhiteSpace(MotDePasseActuel))
        {
            ErreurMotDePasse = "Saisissez votre mot de passe pour générer de nouveaux codes.";
            return;
        }

        EstEnCours = true;
        try
        {
            var serie = await _service.GenererAsync(MotDePasseActuel, CancellationToken.None);
            MotDePasseActuel = string.Empty;
            Codes = serie.Codes.Select((code, i) => new LigneCodeSecours(i + 1, code)).ToList();
            GenereLe = serie.GenereLe.ToLocalTime();
            EstEtapeCodes = true;
        }
        catch (AppelApiEchoueException ex) when (ex.CodeHttp == 400)
        {
            MotDePasseActuel = string.Empty;
            ErreurMotDePasse = ex.Message;
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = "Cette opération nécessite une connexion Internet. Vérifiez la connexion du poste, puis réessayez.";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private bool PeutGenerer => !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutTerminer))]
    private void Terminer()
    {
        Codes = [];
        Fermer(true);
    }

    private bool PeutTerminer => EstEtapeCodes && CodesRanges;

    [RelayCommand]
    private void Annuler()
    {
        // Après génération, on ne ferme pas sans avoir rangé les codes : la série est déjà en place.
        if (EstEnCours || EstEtapeCodes) return;
        MotDePasseActuel = string.Empty;
        Fermer(false);
    }

    public void SignalerCopie() => Signaler("Codes copiés. Collez-les dans un document à imprimer, puis videz le presse-papiers.");

    public void SignalerEnregistrement(string nomFichier) =>
        Signaler($"PDF enregistré : {nomFichier}. Gardez ce fichier hors du poste (clé USB rangée en lieu sûr) ou imprimez-le puis supprimez-le.");

    public void SignalerImpression() => Signaler("Le PDF s'est ouvert dans votre lecteur : imprimez-le depuis celui-ci. Le fichier temporaire sera effacé sous peu.");

    public void SignalerEchecAction(string message)
    {
        MessageAction = null;
        MessageEchecAction = message;
    }

    private void Signaler(string message)
    {
        MessageEchecAction = null;
        MessageAction = message;
    }
}
