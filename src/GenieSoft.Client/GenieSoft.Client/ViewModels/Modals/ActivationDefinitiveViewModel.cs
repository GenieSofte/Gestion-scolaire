using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Les 4 étapes de l'assistant d'activation définitive.</summary>
public enum EtapeActivation
{
    /// <summary>Choisir ce que l'on veut définir.</summary>
    Choix,

    /// <summary>Relire exactement ce qui va être fait, et ses conséquences.</summary>
    Recapitulatif,

    /// <summary>Confirmer avec son mot de passe et une case « j'ai compris ».</summary>
    Confirmation,

    /// <summary>Voir l'issue de chaque option, une par une.</summary>
    Resultat,
}

/// <summary>Une ligne de l'étape « Vérifiez » : ce qui sera fait, puis ce que cela entraîne.</summary>
public sealed record LigneRecapitulatif(string Titre, string Detail);

/// <summary>
/// Assistant de prise de décisions DÉFINITIVES (cycles, types d'enseignement, numéro d'agrément) — RAPPORT.md §93.
/// Une seule modale en 4 étapes (<see cref="EtapeActivation"/>), jamais une modale par-dessus une autre :
/// <see cref="Services.ServiceModal"/> n'en autorise qu'une à la fois (même piège que celui rencontré au §89).
///
/// Principe directeur : la friction est placée AU POINT DE NON-RETOUR, pas à l'entrée de l'écran. Le mot de passe
/// de l'administrateur connecté n'est donc demandé qu'à l'étape finale, juste avant d'agir (ré-authentification
/// « step-up »), accompagné d'une case de compréhension ; le bouton de confirmation reste inactif tant que les
/// deux ne sont pas remplis.
///
/// Chaque option est exécutée indépendamment : l'échec de l'une n'empêche pas les autres, et l'issue est donnée
/// OPTION PAR OPTION (message de succès ou d'échec propre à chacune), jamais un message global ambigu.
/// </summary>
public sealed partial class ActivationDefinitiveViewModel : ModalViewModelBase<ResultatActivationDefinitive>
{
    /// <summary>Même limite que <c>Garde.Longueur(numeroAgrement, 100)</c> du domaine.</summary>
    internal const int LongueurMaxAgrement = 100;

    private readonly IReadOnlyList<DecisionDefinitive> _disponibles;
    private readonly IEtablissementRepository _etablissement;
    private readonly IEtablissementCycleActifRepository _cycles;
    private readonly IEtablissementTypeEnseignementRepository _types;
    private readonly IServiceReverificationMotDePasse _reverification;
    private ResultatActivationDefinitive? _bilan;

    public ActivationDefinitiveViewModel(
        IReadOnlyList<DecisionDefinitive> disponibles, DecisionDefinitive? preselection,
        IEtablissementRepository etablissement, IEtablissementCycleActifRepository cycles,
        IEtablissementTypeEnseignementRepository types, IServiceReverificationMotDePasse reverification)
    {
        _disponibles = disponibles;
        _etablissement = etablissement;
        _cycles = cycles;
        _types = types;
        _reverification = reverification;

        OptionAgrement = disponibles.FirstOrDefault(d => d.Categorie == CategorieDecision.NumeroAgrement);
        OptionsCycles = disponibles.Where(d => d.Categorie == CategorieDecision.Cycle).ToList();
        OptionsTypes = disponibles.Where(d => d.Categorie == CategorieDecision.TypeEnseignement).ToList();

        foreach (var option in disponibles)
        {
            option.ReinitialiserAssistant();
            option.PropertyChanged += SurChangementOption;
        }

        if (preselection is not null && disponibles.Contains(preselection))
        {
            preselection.EstSelectionnee = true;
        }
    }

    // ---------- Options affichées à l'étape « Choix » ----------

    /// <summary>Le numéro d'agrément s'il n'est pas encore défini, sinon null.</summary>
    public DecisionDefinitive? OptionAgrement { get; }

    public IReadOnlyList<DecisionDefinitive> OptionsCycles { get; }

    public IReadOnlyList<DecisionDefinitive> OptionsTypes { get; }

    public bool AOptionsCycles => OptionsCycles.Count > 0;

    public bool AOptionsTypes => OptionsTypes.Count > 0;

    public bool AOptionAgrement => OptionAgrement is not null;

    /// <summary>Options cochées, dans l'ordre d'exécution : agrément, cycles puis types.</summary>
    public IReadOnlyList<DecisionDefinitive> Selectionnees => _disponibles
        .Where(d => d.EstSelectionnee)
        .OrderBy(d => d.Categorie)
        .ToList();

    public int NombreSelectionnees => _disponibles.Count(d => d.EstSelectionnee);

    public string TexteContinuer => NombreSelectionnees switch
    {
        0 => "Continuer",
        1 => "Continuer (1 décision)",
        _ => $"Continuer ({NombreSelectionnees} décisions)",
    };

    // ---------- Étapes ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstEtapeChoix), nameof(EstEtapeRecapitulatif), nameof(EstEtapeConfirmation),
        nameof(EstEtapeResultat), nameof(TitreEtape), nameof(TexteEtape), nameof(AfficherRetour), nameof(AfficherContinuer),
        nameof(AfficherAnnuler))]
    public partial EtapeActivation Etape { get; set; }

    public bool EstEtapeChoix => Etape == EtapeActivation.Choix;

    public bool EstEtapeRecapitulatif => Etape == EtapeActivation.Recapitulatif;

    public bool EstEtapeConfirmation => Etape == EtapeActivation.Confirmation;

    public bool EstEtapeResultat => Etape == EtapeActivation.Resultat;

    // Quels boutons montrer selon l'étape (la vue ne contient aucune logique d'étape).
    public bool AfficherRetour => Etape is EtapeActivation.Recapitulatif or EtapeActivation.Confirmation;

    public bool AfficherContinuer => Etape is EtapeActivation.Choix or EtapeActivation.Recapitulatif;

    public bool AfficherAnnuler => Etape != EtapeActivation.Resultat;

    /// <summary>Vrai si rien n'est coché : la vue affiche alors « Cochez au moins une décision pour continuer ».</summary>
    public bool AucuneSelection => NombreSelectionnees == 0;

    public string TitreEtape => Etape switch
    {
        EtapeActivation.Choix => "Que voulez-vous définir ?",
        EtapeActivation.Recapitulatif => "Vérifiez avant de continuer",
        EtapeActivation.Confirmation => "Confirmez avec votre mot de passe",
        _ => "Résultat",
    };

    public string TexteEtape => Etape switch
    {
        EtapeActivation.Choix => "Étape 1 sur 3",
        EtapeActivation.Recapitulatif => "Étape 2 sur 3",
        EtapeActivation.Confirmation => "Étape 3 sur 3",
        _ => "Terminé",
    };

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    // ---------- Étape « Vérifiez » ----------

    public ObservableCollection<LigneRecapitulatif> LignesRecapitulatif { get; } = [];

    // ---------- Étape « Confirmation » ----------

    [ObservableProperty]
    public partial string MotDePasse { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MotDePasseVisible { get; set; }

    [ObservableProperty]
    public partial bool ConsentementDonne { get; set; }

    [ObservableProperty]
    public partial string? MessageMotDePasse { get; set; }

    /// <summary>Vrai quand le compte est verrouillé après trop d'essais : la confirmation reste impossible.</summary>
    [ObservableProperty]
    public partial bool EstVerrouille { get; set; }

    partial void OnMotDePasseChanged(string value)
    {
        // Une nouvelle frappe efface l'ancien reproche : le message ne doit pas rester affiché pendant la correction.
        if (!EstVerrouille)
        {
            MessageMotDePasse = null;
        }

        ConfirmerCommand.NotifyCanExecuteChanged();
    }

    partial void OnConsentementDonneChanged(bool value) => ConfirmerCommand.NotifyCanExecuteChanged();

    partial void OnEstEnCoursChanged(bool value) => RafraichirCommandes();

    partial void OnEtapeChanged(EtapeActivation value) => RafraichirCommandes();

    // ---------- Étape « Résultat » ----------

    /// <summary>Options exécutées, dans l'ordre, chacune avec son message propre.</summary>
    public ObservableCollection<DecisionDefinitive> Resultats { get; } = [];

    [ObservableProperty]
    public partial string TitreBilan { get; set; } = string.Empty;

    /// <summary>« success », « warn » ou « danger » : variante de bannière du bilan global.</summary>
    [ObservableProperty]
    public partial string ClasseBilan { get; set; } = "success";

    public bool BilanEstSucces => ClasseBilan == "success";

    public bool BilanEstPartiel => ClasseBilan == "warn";

    public bool BilanEstEchec => ClasseBilan == "danger";

    partial void OnClasseBilanChanged(string value)
    {
        OnPropertyChanged(nameof(BilanEstSucces));
        OnPropertyChanged(nameof(BilanEstPartiel));
        OnPropertyChanged(nameof(BilanEstEchec));
    }

    // ---------- Gestion de la sélection ----------

    private void SurChangementOption(object? expediteur, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DecisionDefinitive.EstSelectionnee))
        {
            return;
        }

        // Travail 8 : un seul type d'enseignement. Cocher l'un décoche l'autre, comme un bouton radio.
        if (expediteur is DecisionDefinitive { Categorie: CategorieDecision.TypeEnseignement, EstSelectionnee: true } choisi)
        {
            foreach (var autre in OptionsTypes.Where(o => o != choisi && o.EstSelectionnee))
            {
                autre.EstSelectionnee = false;
            }
        }

        OnPropertyChanged(nameof(NombreSelectionnees));
        OnPropertyChanged(nameof(AucuneSelection));
        OnPropertyChanged(nameof(TexteContinuer));
        OnPropertyChanged(nameof(Selectionnees));
        RafraichirCommandes();
    }

    private void RafraichirCommandes()
    {
        SuivantCommand.NotifyCanExecuteChanged();
        RetourCommand.NotifyCanExecuteChanged();
        ConfirmerCommand.NotifyCanExecuteChanged();
        AnnulerCommand.NotifyCanExecuteChanged();
    }

    // ---------- Navigation entre étapes ----------

    private bool PeutContinuer() =>
        !EstEnCours && ((Etape == EtapeActivation.Choix && NombreSelectionnees > 0) || Etape == EtapeActivation.Recapitulatif);

    [RelayCommand(CanExecute = nameof(PeutContinuer))]
    private void Suivant()
    {
        if (Etape == EtapeActivation.Choix)
        {
            if (!ValiderSaisies())
            {
                return;
            }

            ConstruireRecapitulatif();
            Etape = EtapeActivation.Recapitulatif;
            return;
        }

        MessageMotDePasse = null;
        Etape = EtapeActivation.Confirmation;
    }

    private bool PeutRevenir() => !EstEnCours && (Etape == EtapeActivation.Recapitulatif || Etape == EtapeActivation.Confirmation);

    [RelayCommand(CanExecute = nameof(PeutRevenir))]
    private void Retour()
    {
        // Revenir en arrière ne doit JAMAIS laisser un mot de passe saisi en mémoire ni une compréhension « acquise ».
        MotDePasse = string.Empty;
        ConsentementDonne = false;
        MessageMotDePasse = null;
        Etape = Etape == EtapeActivation.Confirmation ? EtapeActivation.Recapitulatif : EtapeActivation.Choix;
    }

    [RelayCommand]
    private void BasculerVisibiliteMotDePasse() => MotDePasseVisible = !MotDePasseVisible;

    /// <summary>Valide le numéro d'agrément s'il est coché (seule option qui demande une saisie). Faux si une erreur est affichée.</summary>
    private bool ValiderSaisies()
    {
        var valide = true;

        foreach (var option in _disponibles.Where(d => d.ANecessiteSaisie))
        {
            option.ErreurSaisie = null;
            option.ErreurConfirmationSaisie = null;
            if (!option.EstSelectionnee)
            {
                continue;
            }

            var valeur = option.Valeur.Trim();
            if (valeur.Length == 0)
            {
                option.ErreurSaisie = "Saisissez le numéro d'agrément.";
            }
            else if (valeur.Length > LongueurMaxAgrement)
            {
                option.ErreurSaisie = $"Le numéro d'agrément ne peut pas dépasser {LongueurMaxAgrement} caractères.";
            }
            else if (!string.Equals(valeur, option.ValeurConfirmation.Trim(), StringComparison.Ordinal))
            {
                option.ErreurConfirmationSaisie = "Les deux saisies ne sont pas identiques. Vérifiez le numéro puis ressaisissez-le à l'identique.";
            }

            valide &= option.ErreurSaisie is null && option.ErreurConfirmationSaisie is null;
        }

        return valide;
    }

    private void ConstruireRecapitulatif()
    {
        LignesRecapitulatif.Clear();
        foreach (var option in Selectionnees)
        {
            var titre = option.ANecessiteSaisie
                ? $"{option.Libelle} : « {option.Valeur.Trim()} »"
                : option.Categorie == CategorieDecision.Cycle
                    ? $"Activer le cycle « {option.Libelle} »"
                    : $"Activer le type d'enseignement « {option.Libelle} »";
            LignesRecapitulatif.Add(new LigneRecapitulatif(titre, option.Consequence));
        }
    }

    // ---------- Confirmation et exécution ----------

    private bool PeutConfirmer() =>
        Etape == EtapeActivation.Confirmation && !EstEnCours && !EstVerrouille && MotDePasse.Length > 0 && ConsentementDonne;

    [RelayCommand(CanExecute = nameof(PeutConfirmer))]
    private async Task ConfirmerAsync()
    {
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
                MessageMotDePasse = TraducteurErreurs.VersMessageHumain(ex);
                return;
            }

            switch (verification.Statut)
            {
                case StatutReverification.Valide:
                    break;

                case StatutReverification.MotDePasseIncorrect:
                    MotDePasse = string.Empty;
                    MessageMotDePasse = verification.EssaisRestants <= 1
                        ? $"Mot de passe incorrect. Il vous reste {verification.EssaisRestants} essai avant le verrouillage de votre compte."
                        : $"Mot de passe incorrect. Il vous reste {verification.EssaisRestants} essais.";
                    return;

                case StatutReverification.CompteVerrouille:
                    MotDePasse = string.Empty;
                    EstVerrouille = true;
                    MessageMotDePasse = verification.VerrouilleJusquA is { } fin
                        ? $"Trop d'essais. Par sécurité, votre compte est verrouillé jusqu'à {fin.ToLocalTime():HH:mm}. Vous pourrez réessayer à ce moment-là. Aucune décision n'a été prise."
                        : "Trop d'essais. Par sécurité, votre compte est verrouillé pour quelques minutes. Aucune décision n'a été prise.";
                    return;

                default:
                    MotDePasse = string.Empty;
                    MessageMotDePasse = "Impossible de vérifier votre mot de passe sur ce poste pour le moment. Lancez une synchronisation (indicateur en bas de la barre latérale) puis réessayez. Aucune décision n'a été prise.";
                    return;
            }

            // Le mot de passe a servi : il ne reste pas en mémoire pendant l'exécution.
            MotDePasse = string.Empty;
            await ExecuterAsync();
            Etape = EtapeActivation.Resultat;
        }
        finally
        {
            EstEnCours = false;
        }
    }

    private async Task ExecuterAsync()
    {
        Resultats.Clear();
        var reussies = 0;
        var echecs = 0;

        foreach (var option in Selectionnees)
        {
            bool ok;
            string message;
            try
            {
                (ok, message) = option.Categorie switch
                {
                    CategorieDecision.NumeroAgrement => await DefinirAgrementAsync(option),
                    CategorieDecision.Cycle => await ActiverCycleAsync(option),
                    _ => await ActiverTypeAsync(option),
                };
            }
            catch (Exception ex)
            {
                ok = false;
                message = MessageEchec(option, ex);
            }

            option.ResultatReussi = ok;
            option.MessageResultat = message;
            Resultats.Add(option);
            if (ok) reussies++; else echecs++;
        }

        _bilan = new ResultatActivationDefinitive(reussies, echecs);
        (TitreBilan, ClasseBilan) = (reussies, echecs) switch
        {
            (_, 0) => (reussies == 1 ? "La décision a été enregistrée" : "Toutes les décisions ont été enregistrées", "success"),
            (0, _) => (echecs == 1 ? "La décision n'a pas pu être enregistrée" : "Aucune décision n'a pu être enregistrée", "danger"),
            _ => ("Certaines décisions n'ont pas pu être enregistrées", "warn"),
        };
    }

    private async Task<(bool, string)> ActiverCycleAsync(DecisionDefinitive option)
    {
        var cycle = option.Cycle!.Value;
        var actifs = await _cycles.ObtenirCyclesActifsAsync(CancellationToken.None);
        if (actifs.Any(c => c.Cycle == cycle))
        {
            return (true, $"Le cycle « {option.Libelle} » était déjà actif : rien n'a été modifié.");
        }

        await _cycles.ActiverCycleAsync(new ActiverCycleApiRequest(cycle), CancellationToken.None);
        return (true, $"Le cycle « {option.Libelle} » est maintenant actif. Cette décision est définitive.");
    }

    private async Task<(bool, string)> ActiverTypeAsync(DecisionDefinitive option)
    {
        var type = option.TypeEnseignement!.Value;
        var actifs = await _types.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);
        if (actifs.Any(t => t.TypeEnseignement == type))
        {
            return (true, $"Le type d'enseignement « {option.Libelle} » était déjà actif : rien n'a été modifié.");
        }

        await _types.ActiverTypeEnseignementAsync(new ActiverTypeEnseignementApiRequest(type), CancellationToken.None);
        return (true, $"Le type d'enseignement « {option.Libelle} » est maintenant actif. Cette décision est définitive.");
    }

    private async Task<(bool, string)> DefinirAgrementAsync(DecisionDefinitive option)
    {
        var numero = option.Valeur.Trim();

        // Relecture de l'état RÉEL juste avant d'écrire : la requête reprend tous les autres champs tels qu'ils
        // sont enregistrés (jamais ceux d'un formulaire éventuellement modifié ou invalide), pour que cette
        // décision ne touche QUE le numéro d'agrément.
        var courant = await _etablissement.ObtenirEtablissementAsync(CancellationToken.None);
        if (!string.IsNullOrWhiteSpace(courant.NumeroAgrement))
        {
            return string.Equals(courant.NumeroAgrement, numero, StringComparison.Ordinal)
                ? (true, "Ce numéro d'agrément était déjà enregistré : rien n'a été modifié.")
                : (false, $"Un numéro d'agrément est déjà défini pour cet établissement (« {courant.NumeroAgrement} »). Il ne peut plus être modifié. Rien n'a été modifié.");
        }

        await _etablissement.ModifierIdentiteAsync(new ModifierIdentiteEtablissementApiRequest(
            courant.Nom, courant.Ville, courant.Region, courant.Telephone, courant.Email, courant.LogoUrl,
            courant.NomSignataire, courant.FonctionSignataire, numero), CancellationToken.None);
        return (true, $"Le numéro d'agrément « {numero} » est enregistré. Il ne pourra plus être modifié.");
    }

    /// <summary>Message d'échec propre à l'option, avec le motif en langage clair (jamais une trace technique :
    /// <see cref="TraducteurErreurs"/> ne laisse passer que les messages déjà destinés à l'utilisateur).</summary>
    private static string MessageEchec(DecisionDefinitive option, Exception ex)
    {
        var motif = Phrase(TraducteurErreurs.VersMessageHumain(ex));
        return option.Categorie switch
        {
            CategorieDecision.NumeroAgrement => $"Le numéro d'agrément n'a pas pu être enregistré : {motif} Rien n'a été modifié.",
            CategorieDecision.Cycle => $"Le cycle « {option.Libelle} » n'a pas pu être activé : {motif} Rien n'a été modifié pour ce cycle.",
            _ => $"Le type d'enseignement « {option.Libelle} » n'a pas pu être activé : {motif} Rien n'a été modifié pour ce type.",
        };
    }

    private static string Phrase(string texte)
    {
        var propre = texte.Trim();
        return propre.EndsWith('.') || propre.EndsWith('!') || propre.EndsWith('?') ? propre : propre + ".";
    }

    // ---------- Fermeture ----------

    private bool PeutAnnuler() => !EstEnCours;

    /// <summary>Échap / « Annuler ». Avant l'exécution : abandon, rien n'a été fait (résultat null). À l'étape
    /// « Résultat » : équivaut à « Terminer », pour que la carte relise bien l'état après les décisions prises.</summary>
    [RelayCommand(CanExecute = nameof(PeutAnnuler))]
    private void Annuler()
    {
        if (Etape == EtapeActivation.Resultat)
        {
            Terminer();
            return;
        }

        MotDePasse = string.Empty;
        Detacher();
        Fermer(null);
    }

    [RelayCommand]
    private void Terminer()
    {
        Detacher();
        Fermer(_bilan);
    }

    /// <summary>Les options appartiennent à la carte et lui survivent : on se désabonne pour ne pas accumuler
    /// d'abonnements à chaque ouverture de l'assistant.</summary>
    private void Detacher()
    {
        foreach (var option in _disponibles)
        {
            option.PropertyChanged -= SurChangementOption;
        }
    }
}
