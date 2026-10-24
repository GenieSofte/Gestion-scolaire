using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Auth;

/// <summary>
/// « Mot de passe oublié » (lot 2) : un administrateur reprend son compte avec un de ses codes de secours, sans être connecté. Les autres
/// comptes passent par leur administrateur, ce que l'écran dit d'emblée. Remplace la maquette d'origine, qui simulait l'envoi d'un code
/// par e-mail ou SMS sans rien envoyer : aucune de ces voies n'existe, et elles ont été écartées (vol de carte SIM, adresses peu tenues).
///
/// Toute la vérification est faite par le serveur (en ligne seulement) ; ici, on contrôle la saisie avant l'envoi avec les mêmes règles de
/// mot de passe que partout ailleurs, et on traduit chaque issue en un message clair, jamais technique.
/// </summary>
public partial class MotDePasseOublieViewModel : ViewModelBase
{
    /// <summary>En dessous, l'écran de réussite invite à générer une nouvelle série de codes.</summary>
    public const int SeuilCodesRestantsBas = 3;

    private readonly IServiceRecuperationCompte _recuperation;

    public MotDePasseOublieViewModel() : this(
        new ServiceRecuperationCompte(),
        ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(),
        ConteneurApplication.Fournisseur.GetRequiredService<IJournalSynchronisationRepository>())
    {
    }

    public MotDePasseOublieViewModel(
        IServiceRecuperationCompte recuperation, IEtablissementRepository etablissements,
        IAnneeScolaireRepository annees, IJournalSynchronisationRepository journal)
    {
        _recuperation = recuperation;
        Criteres = ReglesMotDePasse.Evaluer(null);
        _ = ChargerPanneauAsync(etablissements, annees, journal);
    }

    /// <summary>Retour à l'écran de connexion (lien « Retour à la connexion », ou bouton de l'écran de réussite).</summary>
    public event EventHandler? RetourConnexionDemande;

    [ObservableProperty]
    public partial string Identifiant { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? IdentifiantErreur { get; set; }

    [ObservableProperty]
    public partial string CodeSecours { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeSecoursErreur { get; set; }

    [ObservableProperty]
    public partial string NouveauMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool NouveauMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? NouveauMotDePasseErreur { get; set; }

    [ObservableProperty]
    public partial string ConfirmerMotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ConfirmerMotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial string? ConfirmerMotDePasseErreur { get; set; }

    /// <summary>Critères du nouveau mot de passe, cochés au fil de la frappe (mêmes règles que Paramètres et la première connexion).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CritereMotDePasse> Criteres { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReinitialiserMotDePasseCommand))]
    public partial bool EstEnCours { get; set; }

    /// <summary>Échec qui ne concerne pas un champ précis (réseau, serveur, trop d'essais, compte désactivé).</summary>
    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial bool EstReussi { get; set; }

    [ObservableProperty]
    public partial string? MessageReussite { get; set; }

    /// <summary>Conseil affiché sous le message de réussite quand il reste peu de codes ; null sinon.</summary>
    [ObservableProperty]
    public partial string? ConseilCodesRestants { get; set; }

    [ObservableProperty]
    public partial string NomEtablissement { get; set; } = "…";

    [ObservableProperty]
    public partial string LocalisationEtablissement { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TexteDerniereSynchronisation { get; set; } = string.Empty;

    partial void OnIdentifiantChanged(string value) => IdentifiantErreur = null;

    partial void OnCodeSecoursChanged(string value) => CodeSecoursErreur = null;

    partial void OnNouveauMotDePasseChanged(string value)
    {
        NouveauMotDePasseErreur = null;
        Criteres = ReglesMotDePasse.Evaluer(value, identifiant: Identifiant);
    }

    partial void OnConfirmerMotDePasseChanged(string value) => ConfirmerMotDePasseErreur = null;

    [RelayCommand]
    private void BasculerVisibiliteNouveauMotDePasse() => NouveauMotDePasseVisible = !NouveauMotDePasseVisible;

    [RelayCommand]
    private void BasculerVisibiliteConfirmerMotDePasse() => ConfirmerMotDePasseVisible = !ConfirmerMotDePasseVisible;

    [RelayCommand]
    private void RetourConnexion() => RetourConnexionDemande?.Invoke(this, EventArgs.Empty);

    [RelayCommand(CanExecute = nameof(PeutReinitialiser))]
    private async Task ReinitialiserMotDePasseAsync()
    {
        MessageErreur = null;
        if (!ValiderSaisie()) return;

        EstEnCours = true;
        try
        {
            var restants = await _recuperation.RecupererAsync(Identifiant.Trim(), CodeSecours, NouveauMotDePasse, CancellationToken.None);
            Reussir(restants);
        }
        catch (RecuperationCompteException ex) when (ex.SurLaSaisie)
        {
            // Identifiant ou code refusé (réponse unique du serveur) : le code saisi est effacé, le reste conservé.
            CodeSecours = string.Empty;
            CodeSecoursErreur = ex.Message;
        }
        catch (RecuperationCompteException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private bool PeutReinitialiser => !EstEnCours;

    private bool ValiderSaisie()
    {
        IdentifiantErreur = string.IsNullOrWhiteSpace(Identifiant) ? "Saisissez votre identifiant de connexion." : null;
        CodeSecoursErreur = CodesSecours.Normaliser(CodeSecours).Length switch
        {
            0 => "Saisissez un de vos codes de secours.",
            CodesSecours.Longueur => null,
            _ => $"Un code de secours compte {CodesSecours.Longueur} caractères, par exemple K7F3-9QMX-2RTA.",
        };
        NouveauMotDePasseErreur = ReglesMotDePasse.Valider(NouveauMotDePasse, identifiant: Identifiant).Erreur(ReglesMotDePasse.ChampNouveau);
        ConfirmerMotDePasseErreur = NouveauMotDePasseErreur is null ? ReglesMotDePasse.ErreurConfirmation(NouveauMotDePasse, ConfirmerMotDePasse) : null;

        return IdentifiantErreur is null && CodeSecoursErreur is null && NouveauMotDePasseErreur is null && ConfirmerMotDePasseErreur is null;
    }

    private void Reussir(int codesRestants)
    {
        CodeSecours = string.Empty;
        NouveauMotDePasse = string.Empty;
        ConfirmerMotDePasse = string.Empty;
        EstReussi = true;
        MessageReussite = codesRestants switch
        {
            0 => "Votre mot de passe a été changé. C'était votre dernier code de secours.",
            1 => "Votre mot de passe a été changé. Il vous reste 1 code de secours.",
            _ => $"Votre mot de passe a été changé. Il vous reste {codesRestants} codes de secours.",
        };
        ConseilCodesRestants = codesRestants <= SeuilCodesRestantsBas
            ? "Générez dès maintenant une nouvelle série dans Paramètres › Sécurité, et rangez-la en lieu sûr."
            : null;
    }

    private async Task ChargerPanneauAsync(IEtablissementRepository etablissements, IAnneeScolaireRepository annees, IJournalSynchronisationRepository journal)
    {
        var panneau = await PanneauEtablissementAcces.ChargerAsync(etablissements, annees, journal, CancellationToken.None);
        NomEtablissement = panneau.NomEtablissement;
        LocalisationEtablissement = panneau.LocalisationEtablissement;
        TexteDerniereSynchronisation = panneau.TexteDerniereSynchronisation;
    }
}
