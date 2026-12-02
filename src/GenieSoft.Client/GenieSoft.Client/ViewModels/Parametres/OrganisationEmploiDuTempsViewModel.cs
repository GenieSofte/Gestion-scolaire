using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>Carte « Emploi du temps » de Paramètres › Académique › Règles (RAPPORT.md §163) : l'école choisit une fois pour toutes
/// si son emploi du temps est le même toute l'année ou différent chaque semaine ; l'écran Emploi du temps s'y adapte. Son propre
/// enregistrement, comme la numérotation des matricules.</summary>
public sealed partial class OrganisationEmploiDuTempsViewModel : SectionParametresViewModelBase
{
    private readonly IServiceOrganisationEdt _service;
    private bool? _enregistre;

    public OrganisationEmploiDuTempsViewModel(IServiceOrganisationEdt service)
    {
        _service = service;
        _ = ChargerAsync();
    }

    /// <summary>Le choix à l'écran : vrai = chaque semaine. Null tant que l'école n'a jamais choisi.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AChangement), nameof(Consequence), nameof(AnneeChoisie), nameof(SemaineChoisie))]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand), nameof(AnnulerCommand))]
    public partial bool? Hebdomadaire { get; set; }

    public bool AnneeChoisie
    {
        get => Hebdomadaire == false;
        set { if (value) Hebdomadaire = false; }
    }

    public bool SemaineChoisie
    {
        get => Hebdomadaire == true;
        set { if (value) Hebdomadaire = true; }
    }

    public bool EstAutorise => GardeDroits.Autorise(CodesPermission.EtablissementModifier);

    public bool EstModifiable => EstAutorise && !EstEnCoursChargement && !ChargementEchoue && !EstEnCours;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstModifiable))]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerCommand), nameof(AnnulerCommand))]
    public partial bool EstEnCours { get; set; }

    public bool AChangement => Hebdomadaire is not null && Hebdomadaire != _enregistre;

    /// <summary>Ce qui se passera, dit AVANT d'enregistrer : rien n'est supprimé, seul l'affichage change.</summary>
    public string? Consequence => !AChangement ? null : Hebdomadaire == true
        ? "L'emploi du temps de l'année servira de modèle à chaque semaine. Une semaine se personnalise depuis l'écran Emploi du temps. Aucun cours n'est supprimé."
        : "Une seule grille pour toute l'année : les semaines déjà personnalisées sont conservées mais masquées. Si une classe n'a que des semaines, l'écran propose de reprendre l'une d'elles comme emploi du temps de l'année.";

    public string EtatActuel => ChargementEchoue ? "Réglage illisible sur ce poste : rouvrez la page pour réessayer." : _enregistre switch
    {
        null => "Pas encore choisi : l'écran Emploi du temps le déduit des périodes saisies. Choisissez pour que tout le monde voie la même chose.",
        true => "Actuellement : différent chaque semaine.",
        false => "Actuellement : le même toute l'année.",
    };

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            _enregistre = await _service.ObtenirAsync(CancellationToken.None);
            Hebdomadaire = _enregistre;
        }, "L'organisation de l'emploi du temps n'a pas pu être lue sur ce poste.");
        OnPropertyChanged(nameof(EtatActuel));
        OnPropertyChanged(nameof(EstModifiable));
    }

    private bool PeutEnregistrer() => AChangement && EstAutorise && !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerAsync()
    {
        if (Hebdomadaire is not { } choix) return;
        EffacerMessages();
        EstEnCours = true;
        try
        {
            await _service.DefinirAsync(choix, CancellationToken.None);
            _enregistre = choix;
            Reussir($"Emploi du temps : {ServiceOrganisationEdtLocal.Libelle(choix).ToLowerInvariant()}. L'écran Emploi du temps s'adapte dès sa prochaine ouverture.");
        }
        catch (Exception ex)
        {
            Echouer($"Le réglage n'a pas pu être enregistré : {Phrase(Traduire(ex, "réessayez."))}");
        }
        finally
        {
            EstEnCours = false;
            OnPropertyChanged(nameof(AChangement));
            OnPropertyChanged(nameof(Consequence));
            OnPropertyChanged(nameof(EtatActuel));
            EnregistrerCommand.NotifyCanExecuteChanged();
            AnnulerCommand.NotifyCanExecuteChanged();
        }
    }

    private bool PeutAnnuler() => AChangement && !EstEnCours;

    [RelayCommand(CanExecute = nameof(PeutAnnuler))]
    private void Annuler()
    {
        Hebdomadaire = _enregistre;
        EffacerMessages();
    }
}
