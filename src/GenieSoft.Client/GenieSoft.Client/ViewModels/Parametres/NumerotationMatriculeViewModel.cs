using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Carte « Numérotation des matricules » de Paramètres › Académique › Règles (RAPPORT.md §139).
/// <list type="bullet">
/// <item>Saisie manuelle ou numérotation automatique d'après un modèle : préfixe, année, nombre de chiffres, premier numéro, remise à 1 chaque année.</item>
/// <item>L'aperçu du matricule se met à jour à chaque frappe ; chaque champ a son message d'erreur, avec les règles du Domaine.</item>
/// <item>Passer à l'automatique demande une confirmation dans la carte : le choix devient définitif dès le premier numéro attribué.</item>
/// <item>Une fois des numéros attribués, le retour à la saisie manuelle n'est plus proposé ; le modèle reste modifiable pour les élèves suivants.</item>
/// </list>
/// Elle a son propre bouton « Enregistrer », distinct de la barre des règles : son effet n'est pas le même.
/// </summary>
public sealed partial class NumerotationMatriculeViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "La numérotation des matricules n'a pas pu être chargée sur ce poste.";
    private const string EchecEnregistrement = "La numérotation des matricules n'a pas pu être enregistrée sur ce poste. Votre saisie est conservée : vous pouvez réessayer.";

    private readonly IServiceMatricules _service;
    private bool _application;
    private EtatNumerotationMatricule? _etat;

    public NumerotationMatriculeViewModel(IServiceMatricules service)
    {
        _service = service;
        _ = ChargerAsync();
    }

    // ---------- État enregistré ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitreMode), nameof(TexteMode), nameof(PeutRevenirAuManuel))]
    public partial bool EstAutomatiqueEnregistre { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteMode), nameof(PeutRevenirAuManuel))]
    public partial bool EstVerrouille { get; set; }

    [ObservableProperty]
    public partial string? TexteReserve { get; set; }

    /// <summary>Élèves sans matricule alors que la numérotation est automatique (saisis sans, en manuel) ; null s'il n'y en a pas.</summary>
    [ObservableProperty]
    public partial string? TexteManquants { get; set; }

    [ObservableProperty]
    public partial string? ConfirmationManquants { get; set; }

    public string TitreMode => EstAutomatiqueEnregistre ? "Numérotation automatique" : "Saisie manuelle";

    public string TexteMode => !EstAutomatiqueEnregistre
        ? "Le matricule de chaque élève est saisi à l'inscription. Un matricule déjà attribué est refusé."
        : EstVerrouille
            ? "Les matricules sont attribués à l'inscription, d'après le modèle ci-dessous. Ce choix est définitif : des numéros ont déjà été attribués."
            : "Les matricules seront attribués à l'inscription, d'après le modèle ci-dessous. Tant qu'aucun numéro n'est attribué, vous pouvez revenir à la saisie manuelle.";

    // ---------- Saisie ----------

    /// <summary>Le mode choisi à l'écran (pas encore enregistré).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherModele))]
    public partial bool AutomatiqueChoisi { get; set; }

    public bool AfficherModele => AutomatiqueChoisi;

    public bool PeutRevenirAuManuel => EstAutomatiqueEnregistre && !EstVerrouille;

    [ObservableProperty]
    public partial string Prefixe { get; set; } = string.Empty;

    /// <summary>0 : pas d'année ; 1 : année sur 4 chiffres (2026) ; 2 : sur 2 chiffres (26).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemiseAnnuellePossible))]
    public partial int AnneeIndex { get; set; }

    [ObservableProperty]
    public partial decimal? Chiffres { get; set; } = 4m;

    [ObservableProperty]
    public partial decimal? NumeroDepart { get; set; } = 1m;

    [ObservableProperty]
    public partial bool RemiseAnnuelle { get; set; }

    public bool RemiseAnnuellePossible => AnneeIndex != 0;

    [ObservableProperty]
    public partial string? PrefixeErreur { get; set; }

    [ObservableProperty]
    public partial string? ChiffresErreur { get; set; }

    [ObservableProperty]
    public partial string? DepartErreur { get; set; }

    [ObservableProperty]
    public partial string? RemiseErreur { get; set; }

    [ObservableProperty]
    public partial string Apercu { get; set; } = string.Empty;

    /// <summary>Texte de la confirmation affichée avant de passer à l'automatique ; null quand aucune confirmation n'est demandée.</summary>
    [ObservableProperty]
    public partial string? ConfirmationDemandee { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand), nameof(ConfirmerCommand), nameof(DemanderAttributionManquantsCommand), nameof(AttribuerManquantsCommand))]
    public partial bool EstEnCoursEnregistrement { get; set; }

    public bool EstAutorise => GardeDroits.Autorise(CodesPermission.EtablissementModifier);

    public bool EstModifiable => EstAutorise && !EstEnCoursChargement && !ChargementEchoue;

    partial void OnAutomatiqueChoisiChanged(bool value) => SurSaisie();
    partial void OnPrefixeChanged(string value) => SurSaisie();
    partial void OnAnneeIndexChanged(int value)
    {
        if (value == 0 && RemiseAnnuelle) RemiseAnnuelle = false;
        SurSaisie();
    }
    partial void OnChiffresChanged(decimal? value) => SurSaisie();
    partial void OnNumeroDepartChanged(decimal? value) => SurSaisie();
    partial void OnRemiseAnnuelleChanged(bool value) => SurSaisie();

    private static AnneeDansMatricule Annee(int index) => index switch
    {
        1 => AnneeDansMatricule.QuatreChiffres,
        2 => AnneeDansMatricule.DeuxChiffres,
        _ => AnneeDansMatricule.Aucune,
    };

    private static int Index(AnneeDansMatricule annee) => annee switch
    {
        AnneeDansMatricule.QuatreChiffres => 1,
        AnneeDansMatricule.DeuxChiffres => 2,
        _ => 0,
    };

    /// <summary>Le modèle saisi ; null si un champ numérique est vide ou non entier (l'erreur est alors affichée sous le champ).</summary>
    private FormatMatricule? Format()
    {
        if (Chiffres is not { } c || c != decimal.Truncate(c) || NumeroDepart is not { } d || d != decimal.Truncate(d) || d > int.MaxValue)
            return null;
        return new FormatMatricule(Prefixe, Annee(AnneeIndex), (int)c, (int)d, RemiseAnnuelle);
    }

    private void SurSaisie()
    {
        if (_application) return;
        ConfirmationDemandee = null;
        EffacerMessages();
        Valider();
    }

    /// <summary>Messages sous les champs et aperçu ; vrai si le modèle est valide.</summary>
    private bool Valider()
    {
        var format = Format();
        if (format is null)
        {
            PrefixeErreur = RemiseErreur = null;
            ChiffresErreur = Chiffres is { } c && c == decimal.Truncate(c) ? null : "Indiquez le nombre de chiffres du compteur (de 3 à 6).";
            DepartErreur = NumeroDepart is { } d && d == decimal.Truncate(d) && d <= int.MaxValue ? null : "Indiquez le premier numéro (un nombre entier entre 1 et 999 999).";
            Apercu = string.Empty;
            return false;
        }

        var resultat = ReglesMatricule.Valider(format);
        PrefixeErreur = resultat.Erreur(ReglesMatricule.ChampPrefixe);
        ChiffresErreur = resultat.Erreur(ReglesMatricule.ChampChiffres);
        DepartErreur = resultat.Erreur(ReglesMatricule.ChampDepart);
        RemiseErreur = resultat.Erreur(ReglesMatricule.ChampRemise);
        var annee = _etat?.AnneeDebut ?? DateTime.Today.Year;
        Apercu = resultat.EstValide
            ? $"Exemple : {ReglesMatricule.Formater(format, annee, format.NumeroDepart)}, puis {ReglesMatricule.Formater(format, annee, format.NumeroDepart + 1)}…"
            : string.Empty;
        return resultat.EstValide;
    }

    // ---------- Chargement ----------

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var etat = await _service.ObtenirEtatAsync(CancellationToken.None);
            Appliquer(etat);
        }, EchecChargement);
    }

    protected override void SurChargementTermine()
    {
        OnPropertyChanged(nameof(EstModifiable));
        EnregistrerCommand.NotifyCanExecuteChanged();
        ConfirmerCommand.NotifyCanExecuteChanged();
        RevenirAuManuelCommand.NotifyCanExecuteChanged();
        DemanderAttributionManquantsCommand.NotifyCanExecuteChanged();
        AttribuerManquantsCommand.NotifyCanExecuteChanged();
    }

    private void Appliquer(EtatNumerotationMatricule etat)
    {
        _etat = etat;
        _application = true;
        try
        {
            EstAutomatiqueEnregistre = etat.Automatique;
            EstVerrouille = etat.Verrouille;
            AutomatiqueChoisi = etat.Automatique;
            Prefixe = etat.Format.Prefixe ?? string.Empty;
            AnneeIndex = Index(etat.Format.Annee);
            Chiffres = etat.Format.Chiffres;
            NumeroDepart = etat.Format.NumeroDepart;
            RemiseAnnuelle = etat.Format.RemiseAnnuelle;
            ConfirmationDemandee = null;
        }
        finally
        {
            _application = false;
        }

        TexteReserve = !etat.Automatique ? null
            : etat.AnneeDebut is null ? "Aucune année scolaire n'est en cours : créez-la dans Paramètres › Académique, sinon aucun matricule ne peut être attribué."
            : etat.ProchainMatricule is { } prochain ? $"Sur ce poste, le prochain élève recevra {prochain} ({etat.NumerosEnReserve} numéro(s) en réserve)."
            : "Ce poste n'a pas encore de numéros en réserve : il en reçoit à la prochaine synchronisation, dès qu'il est connecté au réseau.";
        TexteManquants = etat.Automatique && etat.ElevesSansMatricule > 0
            ? $"{etat.ElevesSansMatricule} élève(s) n'ont pas encore de matricule." : null;
        ConfirmationManquants = null;
        Valider();
        RevenirAuManuelCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private void DemanderAttributionManquants()
    {
        EffacerMessages();
        ConfirmationManquants = $"{_etat?.ElevesSansMatricule} élève(s) vont recevoir un matricule, à la suite des numéros de ce poste, "
            + "par ordre alphabétique. Ces matricules ne pourront plus être modifiés.";
    }

    [RelayCommand]
    private void AnnulerAttributionManquants() => ConfirmationManquants = null;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task AttribuerManquantsAsync()
    {
        ConfirmationManquants = null;
        EstEnCoursEnregistrement = true;
        try
        {
            var nombre = await _service.AttribuerManquantsAsync(CancellationToken.None);
            Appliquer(await _service.ObtenirEtatAsync(CancellationToken.None));
            Reussir(nombre == 0 ? "Tous les élèves ont déjà un matricule : rien n'a changé."
                : $"{nombre} élève(s) ont reçu leur matricule. Il apparaît sur leur fiche et sera envoyé au serveur à la prochaine synchronisation.");
        }
        catch (Exception ex)
        {
            var message = Traduire(ex, EchecEnregistrement);
            Echouer(message == EchecEnregistrement
                ? "Les matricules n'ont pas pu être attribués sur ce poste. Aucun élève n'a été modifié : vous pouvez réessayer."
                : $"Les matricules n'ont pas été attribués : {Phrase(message)}");
        }
        finally
        {
            EstEnCoursEnregistrement = false;
        }
    }

    // ---------- Enregistrer ----------

    private bool PeutEnregistrer() => EstModifiable && !EstEnCoursEnregistrement;

    /// <summary>Enregistre le mode choisi et le modèle. Passer de la saisie manuelle à l'automatique demande d'abord une confirmation.</summary>
    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        EffacerMessages();
        if (!AutomatiqueChoisi)
        {
            // Rien à enregistrer pour la saisie manuelle : le retour à elle passe par « Revenir à la saisie manuelle ».
            if (!EstAutomatiqueEnregistre) Reussir("La saisie manuelle est déjà en place : rien n'a changé.");
            return;
        }

        if (!Valider())
        {
            Echouer("Corrigez les champs signalés en rouge avant d'enregistrer.");
            return;
        }

        if (!EstAutomatiqueEnregistre)
        {
            ConfirmationDemandee =
                $"Les nouveaux élèves recevront un matricule automatique, à commencer par {ExempleSuivant()}. Dès le premier matricule attribué, "
                + "vous ne pourrez plus revenir à la saisie manuelle. Les élèves déjà inscrits gardent leur matricule.";
            return;
        }

        await EcrireAsync(automatique: true,
            "Le modèle des matricules est enregistré. Il vaut pour les élèves suivants : les matricules déjà attribués ne changent pas.");
    }

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task ConfirmerAsync()
    {
        if (ConfirmationDemandee is null) return;
        ConfirmationDemandee = null;
        await EcrireAsync(automatique: true,
            $"La numérotation automatique est activée : le prochain élève recevra {ExempleSuivant()}. Les numéros arrivent sur chaque poste à sa prochaine synchronisation.");
    }

    [RelayCommand]
    private void AnnulerConfirmation() => ConfirmationDemandee = null;

    private bool PeutRevenir() => PeutEnregistrer() && PeutRevenirAuManuel;

    [RelayCommand(CanExecute = nameof(PeutRevenir))]
    private Task RevenirAuManuelAsync() =>
        EcrireAsync(automatique: false, "La saisie manuelle est rétablie : le matricule de chaque élève sera saisi à l'inscription.");

    private string ExempleSuivant() =>
        Format() is { } f ? ReglesMatricule.Formater(f, _etat?.AnneeDebut ?? DateTime.Today.Year, f.NumeroDepart) : string.Empty;

    private async Task EcrireAsync(bool automatique, string succes)
    {
        var format = Format() ?? _etat?.Format ?? FormatMatricule.ParDefaut;
        EstEnCoursEnregistrement = true;
        try
        {
            await _service.DefinirNumerotationAsync(automatique, format, CancellationToken.None);
            Appliquer(await _service.ObtenirEtatAsync(CancellationToken.None));
            Reussir(succes);
        }
        catch (Exception ex)
        {
            var message = Traduire(ex, EchecEnregistrement);
            Echouer(message == EchecEnregistrement ? message : $"La numérotation n'a pas été enregistrée : {Phrase(message)}");
        }
        finally
        {
            EstEnCoursEnregistrement = false;
        }
    }
}
