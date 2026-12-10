using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Paramètres › Identité, carte « Signature et cachet » (RAPPORT.md §127.5, lot 4). La direction y dépose la signature et le cachet photographiés ou
/// scannés sur une feuille blanche (le code-behind les fait traiter par TraitementVisuelOfficiel : fond transparent, recadrage, PNG), les voit sur
/// une carte d'exemple AVANT d'enregistrer, puis confirme par son mot de passe ; elle peut aussi les retirer (mot de passe aussi), et choisir ce que
/// portent les cartes : « Signature et cachet numériques » ou « Zone vide, signée et tamponnée à la main ».
///
/// Contrairement au reste de l'onglet, chaque action s'enregistre aussitôt (elle n'attend pas « Enregistrer ») : comme les décisions définitives,
/// ce sont des actions sensibles, confirmées une à une.
/// </summary>
public sealed partial class ParametresSignatureViewModel : ViewModelBase
{
    private const string PhraseHorsLigne = "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.";
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IEtablissementRepository _serviceEtablissement;
    private readonly IServiceVisuelsOfficiels? _serviceVisuels;
    private readonly IServiceReverificationMotDePasse _reverification;

    private EtablissementApiDto? _etablissement;
    private IReadOnlyList<VisuelOfficielLigne> _visuels = [];

    /// <summary>L'action en attente du mot de passe : déposer (avec l'image) ou retirer.</summary>
    private (TypeVisuelOfficiel Type, byte[]? Png)? _enAttente;

    public ParametresSignatureViewModel(
        IEtablissementRepository serviceEtablissement, IServiceVisuelsOfficiels? serviceVisuels, IServiceReverificationMotDePasse reverification)
    {
        _serviceEtablissement = serviceEtablissement;
        _serviceVisuels = serviceVisuels;
        _reverification = reverification;
        _ = ChargerAsync();
    }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    /// <summary>Droit dédié de la direction (RAPPORT.md §127.6-E).</summary>
    public bool PeutGerer => _serviceVisuels is not null && GardeDroits.Autorise(CodesPermission.EtablissementSignatureGerer);

    public string TexteDroit => "Seule la direction peut déposer, remplacer ou retirer la signature et le cachet.";

    // ---------- Choix ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstZoneManuelle))]
    public partial bool SignatureNumerique { get; set; }

    public bool EstZoneManuelle => !SignatureNumerique;

    [RelayCommand]
    private async Task ChoisirNumeriqueAsync(bool numerique)
    {
        if (!PeutGerer || _serviceVisuels is null) return;

        EffacerMessages();
        try
        {
            await _serviceVisuels.ChoisirSignatureNumeriqueAsync(numerique, CancellationToken.None);
            SignatureNumerique = numerique;
            MessageConfirmation = (numerique
                ? "Les cartes porteront la signature et le cachet numériques."
                + (ASignature || ACachet ? string.Empty : " Déposez-les ci-dessous : sans image, la zone reste vide.")
                : "Les cartes auront la zone vide, à signer et tamponner à la main.") + $" {PhraseHorsLigne}";
        }
        catch (Exception ex)
        {
            MessageErreur = $"Le choix n'a pas pu être enregistré. {TraducteurErreurs.VersMessageHumain(ex)}";
        }
    }

    // ---------- Images ----------

    public bool ASignature => Image(TypeVisuelOfficiel.Signature) is not null;

    public bool ACachet => Image(TypeVisuelOfficiel.Cachet) is not null;

    public string? Signature => VisuelsCarte.DataUri(Image(TypeVisuelOfficiel.Signature)?.Png);

    public string? Cachet => VisuelsCarte.DataUri(Image(TypeVisuelOfficiel.Cachet)?.Png);

    /// <summary>« Déposée le 26 octobre 2026 par Moussa Garba. » ou « Aucune signature enregistrée. »</summary>
    public string EtatSignature => Etat(TypeVisuelOfficiel.Signature);

    public string EtatCachet => Etat(TypeVisuelOfficiel.Cachet);

    /// <summary>Le code-behind a traité le fichier choisi : « Avant / Après » et la carte d'exemple le montrent, le mot de passe est demandé.
    /// <paramref name="avant"/> (l'image choisie, réduite) n'est que montré, jamais enregistré.</summary>
    public void PreparerDepot(TypeVisuelOfficiel type, byte[] png, byte[]? avant = null)
    {
        if (!PeutGerer) return;
        EffacerMessages();
        ApercuAvant = VisuelsCarte.DataUri(avant);
        ApercuApres = VisuelsCarte.DataUri(png);
        OuvrirConfirmation((type, png));
    }

    /// <summary>« Avant » : l'image choisie ; « Après » : le résultat sur un damier, qui montre la vraie transparence (RAPPORT.md §149).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherAvantApres))]
    public partial string? ApercuAvant { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherAvantApres))]
    public partial string? ApercuApres { get; set; }

    public bool AfficherAvantApres => ApercuApres is not null;

    /// <summary>Repasse une image déjà enregistrée dans le nettoyage actuel (images déposées avant le §149), sans la reprendre en photo.</summary>
    [RelayCommand]
    private void NettoyerANouveau(TypeVisuelOfficiel type)
    {
        if (!PeutGerer || Image(type)?.Png is not { } png) return;
        var resultat = Utilitaires.TraitementVisuelOfficiel.Traiter(png, type);
        if (resultat.Png is null)
        {
            RejeterFichier(resultat.Erreur ?? "Cette image n'a pas pu être nettoyée : choisissez une nouvelle photo.");
            return;
        }

        PreparerDepot(type, resultat.Png, png);
    }

    /// <summary>Le fichier choisi a été refusé au traitement : sa raison, telle quelle.</summary>
    public void RejeterFichier(string message)
    {
        MessageConfirmation = null;
        MessageErreur = message;
    }

    [RelayCommand]
    private void DemanderRetrait(TypeVisuelOfficiel type)
    {
        if (!PeutGerer || Image(type) is null) return;
        EffacerMessages();
        OuvrirConfirmation((type, null));
    }

    // ---------- Confirmation par mot de passe ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitreConfirmation), nameof(TexteConfirmer), nameof(TexteAideConfirmation))]
    public partial bool EstConfirmationOuverte { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmerCommand))]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageMotDePasse { get; set; }

    public string TitreConfirmation => _enAttente is { } a
        ? $"{(a.Png is null ? "Retirer" : "Enregistrer")} {VisuelOfficiel.Designation(a.Type)}"
        : string.Empty;

    public string TexteConfirmer => _enAttente is { Png: null } ? "Retirer" : "Enregistrer";

    public string TexteAideConfirmation => _enAttente is { Png: null }
        ? "Les prochaines cartes auront la zone vide, à signer et tamponner à la main. Saisissez votre mot de passe pour confirmer."
        : "Le fond a été retiré. Comparez « Avant » et « Après » (le damier montre ce qui est transparent) et l'aperçu sur la carte, "
          + "puis saisissez votre mot de passe pour confirmer.";

    private bool PeutConfirmer() => EstConfirmationOuverte && MotDePasse.Length > 0 && !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
        if (_enAttente is not { } attente || _serviceVisuels is null) return;

        EstEnCours = true;
        MessageMotDePasse = null;
        try
        {
            ResultatReverification verification;
            try
            {
                verification = await _reverification.VerifierAsync(MotDePasse, CancellationToken.None);
            }
            catch (Exception ex)
            {
                MotDePasse = string.Empty;
                MessageMotDePasse = TraducteurErreurs.VersMessageHumain(ex);
                return;
            }

            // Le mot de passe a servi : il ne reste pas en mémoire.
            MotDePasse = string.Empty;
            if (MessageRefusMotDePasse(verification) is { } refus)
            {
                MessageMotDePasse = refus;
                return;
            }

            var designation = VisuelOfficiel.Designation(attente.Type);
            var sujet = char.ToUpper(designation[0], Francais) + designation[1..];
            var feminin = attente.Type == TypeVisuelOfficiel.Signature;
            try
            {
                if (attente.Png is { } png)
                {
                    await _serviceVisuels.DeposerAsync(attente.Type, png, CancellationToken.None);
                    MessageConfirmation = SignatureNumerique
                        ? $"{sujet} est {(feminin ? "enregistrée" : "enregistré")} : {(feminin ? "elle" : "il")} figurera sur les prochaines cartes. {PhraseHorsLigne}"
                        : $"{sujet} est {(feminin ? "enregistrée" : "enregistré")}. Les cartes gardent la zone vide tant que « Signature et cachet "
                          + $"numériques » n'est pas choisi. {PhraseHorsLigne}";
                }
                else
                {
                    await _serviceVisuels.RetirerAsync(attente.Type, CancellationToken.None);
                    MessageConfirmation = $"{sujet} est {(feminin ? "retirée" : "retiré")} : les prochaines cartes auront la zone vide, "
                                          + $"à {(feminin ? "signer" : "tamponner")} à la main. {PhraseHorsLigne}";
                }
            }
            catch (Exception ex)
            {
                var participe = attente.Png is null ? (feminin ? "retirée" : "retiré") : (feminin ? "enregistrée" : "enregistré");
                FermerConfirmation();
                MessageErreur = $"{sujet} n'a pas pu être {participe}. {TraducteurErreurs.VersMessageHumain(ex)}";
                return;
            }

            FermerConfirmation();
            await RechargerVisuelsAsync();
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void AnnulerConfirmation() => FermerConfirmation();

    // ---------- Aperçu ----------

    /// <summary>La carte d'un élève d'exemple, avec la signature et le cachet (en attente ou enregistrés) : ce que porteront les cartes. Null si les
    /// mentions officielles manquent (la raison est alors dans <see cref="RefusApercu"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherApercu))]
    public partial DocumentCarteScolaire? ApercuCarte { get; set; }

    [ObservableProperty]
    public partial string? RefusApercu { get; set; }

    public bool AfficherApercu => ApercuCarte is not null;

    // ---------- Messages ----------

    [ObservableProperty]
    public partial string? MessageConfirmation { get; set; }
    partial void OnMessageConfirmationChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); } // notification flottante (RAPPORT §205)

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [RelayCommand]
    private void FermerMessage() => EffacerMessages();

    // ---------- Chargement ----------

    private async Task ChargerAsync()
    {
        EstChargement = true;
        try
        {
            _etablissement = await _serviceEtablissement.ObtenirEtablissementAsync(CancellationToken.None);
            SignatureNumerique = _etablissement.SignatureNumeriqueCarte;
            _visuels = _serviceVisuels is null ? [] : await _serviceVisuels.ObtenirAsync(CancellationToken.None);
            NotifierImages();
        }
        catch (Exception)
        {
            MessageErreur = "La signature et le cachet n'ont pas pu être lus sur ce poste. Rouvrez Paramètres pour réessayer.";
        }
        finally
        {
            EstChargement = false;
        }
    }

    private async Task RechargerVisuelsAsync()
    {
        if (_serviceVisuels is null) return;
        try
        {
            _visuels = await _serviceVisuels.ObtenirAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // L'enregistrement a réussi ; seul l'affichage n'a pas pu être relu : il le sera à la prochaine ouverture.
        }

        NotifierImages();
    }

    private void NotifierImages()
    {
        OnPropertyChanged(nameof(ASignature));
        OnPropertyChanged(nameof(ACachet));
        OnPropertyChanged(nameof(Signature));
        OnPropertyChanged(nameof(Cachet));
        OnPropertyChanged(nameof(EtatSignature));
        OnPropertyChanged(nameof(EtatCachet));
        OnPropertyChanged(nameof(PeutGerer));
        ConstruireApercu();
    }

    /// <summary>La carte d'exemple : l'établissement réel, un élève inventé (« EXEMPLE »), la signature et le cachet en attente à la place de ceux
    /// enregistrés.</summary>
    private void ConstruireApercu()
    {
        if (_etablissement is null) return;

        var signature = _enAttente is { Type: TypeVisuelOfficiel.Signature } s ? VisuelsCarte.DataUri(s.Png) : Signature;
        var cachet = _enAttente is { Type: TypeVisuelOfficiel.Cachet } c ? VisuelsCarte.DataUri(c.Png) : Cachet;
        var debut = DateTime.Today.Month >= 9 ? DateTime.Today.Year : DateTime.Today.Year - 1;
        var annee = new AnneeScolaireApiDto(Guid.Empty, $"{debut}-{debut + 1}", new DateTime(debut, 9, 1), new DateTime(debut + 1, 7, 1));
        var classe = new ClasseApiDto(Guid.Empty, "6e A", Guid.Empty, null, Guid.Empty, null, CycleApi.College, TypeEnseignementApi.General, null);
        var eleve = new EleveApiDto(Guid.Empty, "EXEMPLE", "Aïchatou", "Exemple", Guid.Empty, true, "F", new DateTime(debut - 13, 3, 14), null);
        var resultat = ConstructeurCarteScolaire.Construire(new EntreeCarteScolaire(
            eleve, classe, annee, _etablissement with { SignatureNumeriqueCarte = true },
            CarteScolaire.ComposerNumero("EXEMPLE", debut, 1), null, new VisuelsCarte(signature, cachet)));
        ApercuCarte = resultat.Document;
        RefusApercu = resultat.Refus;
    }

    // ---------- Aides ----------

    private VisuelOfficielLigne? Image(TypeVisuelOfficiel type) => _visuels.FirstOrDefault(v => v.Type == type);

    private string Etat(TypeVisuelOfficiel type) => Image(type) is { } v
        ? $"{(type == TypeVisuelOfficiel.Signature ? "Déposée" : "Déposé")} le {v.DeposeLe.ToLocalTime().ToString("d MMMM yyyy", Francais)}"
          + (v.DeposePar is { } par ? $" par {par}." : ".")
        : type == TypeVisuelOfficiel.Signature ? "Aucune signature enregistrée." : "Aucun cachet enregistré.";

    private void OuvrirConfirmation((TypeVisuelOfficiel Type, byte[]? Png) attente)
    {
        _enAttente = attente;
        MotDePasse = string.Empty;
        MessageMotDePasse = null;
        EstConfirmationOuverte = true;
        OnPropertyChanged(nameof(TitreConfirmation));
        OnPropertyChanged(nameof(TexteConfirmer));
        OnPropertyChanged(nameof(TexteAideConfirmation));
        ConfirmerCommand.NotifyCanExecuteChanged();
        ConstruireApercu();
    }

    private void FermerConfirmation()
    {
        _enAttente = null;
        ApercuAvant = null;
        ApercuApres = null;
        MotDePasse = string.Empty;
        MessageMotDePasse = null;
        EstConfirmationOuverte = false;
        ConfirmerCommand.NotifyCanExecuteChanged();
        ConstruireApercu();
    }

    private void EffacerMessages()
    {
        MessageConfirmation = null;
        MessageErreur = null;
    }

    /// <summary>Le message d'un mot de passe refusé ; null s'il est correct (même texte que les autres confirmations par mot de passe, §93).</summary>
    private static string? MessageRefusMotDePasse(ResultatReverification verification) => verification.Statut switch
    {
        StatutReverification.Valide => null,
        StatutReverification.MotDePasseIncorrect => verification.EssaisRestants <= 1
            ? $"Mot de passe incorrect. Il vous reste {verification.EssaisRestants} essai avant le verrouillage de votre compte."
            : $"Mot de passe incorrect. Il vous reste {verification.EssaisRestants} essais.",
        StatutReverification.CompteVerrouille => verification.VerrouilleJusquA is { } fin
            ? $"Trop d'essais. Par sécurité, votre compte est verrouillé jusqu'à {fin.ToLocalTime():HH:mm}. Rien n'a été modifié."
            : "Trop d'essais. Par sécurité, votre compte est verrouillé pour quelques minutes. Rien n'a été modifié.",
        _ => "Impossible de vérifier votre mot de passe sur ce poste pour le moment. Lancez une synchronisation, puis réessayez. Rien n'a été modifié.",
    };
}
