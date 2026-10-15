using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Section « Règles » de Paramètres &gt; Académique : seuil de passage, délai de justification d'une absence, capacité maximale d'une
/// classe, blocage du bulletin en cas d'impayé. Refonte du 2026-10-15 (RAPPORT.md §96, Phase 1) :
/// <list type="bullet">
/// <item>Même mécanique que l'identité (§95) : « Enregistrer » ne s'active que s'il y a une modification, « Annuler » rétablit l'état
/// enregistré, la saisie est validée champ par champ avec un message propre à chaque champ, l'interface avertit avant de quitter.</item>
/// <item>Si le chargement échoue, le formulaire est VERROUILLÉ : enregistrer des valeurs par défaut écraserait les vraies.</item>
/// <item>Bornes du Domaine (<see cref="ReglesParametresAcademiques"/>) : seuil de 0 à 20 par pas de 0,25, délai de 0 à 365 jours entiers,
/// capacité de 1 à 500. Un champ effacé donne un message qui dit quoi saisir, pas un zéro silencieux.</item>
/// <item>Le mode de génération du matricule n'est plus proposé : « Automatique » n'a jamais généré un seul numéro (la saisie reste
/// manuelle à l'inscription). La valeur enregistrée est transmise telle quelle, jamais modifiée d'ici.</item>
/// </list>
/// Ces réglages ne sont pas tous appliqués par le reste de l'application : <see cref="AppliqueTexteSeuil"/> et ses semblables, avec le repère « Pas encore appliqué » de la vue, le disent
/// honnêtement à l'écran au lieu de promettre un effet inexistant.
/// </summary>
public sealed partial class ReglesAcademiquesViewModel : SectionAcademiqueViewModelBase
{
    private const string EchecChargement = "Les règles académiques de l'établissement n'ont pas pu être chargées sur ce poste.";
    private const string EchecEnregistrement = "Les réglages n'ont pas pu être enregistrés sur ce poste. Vos modifications sont conservées à l'écran : vous pouvez réessayer.";

    private readonly IEtablissementRepository _etablissement;

    private sealed record EtatEnregistre(decimal? Seuil, decimal? Delai, decimal? Capacite, bool Blocage);

    private EtatEnregistre? _enregistre;

    /// <summary>Vrai pendant qu'on applique un état (chargement, annulation) : ces changements ne sont pas des saisies à valider.</summary>
    private bool _application;

    public ReglesAcademiquesViewModel(IEtablissementRepository etablissement)
    {
        _etablissement = etablissement;
        _ = ChargerAsync();
    }

    // ---------- Champs ----------

    [ObservableProperty]
    public partial decimal? SeuilMoyennePassage { get; set; } = 10m;

    [ObservableProperty]
    public partial decimal? DelaiJustificationAbsenceJours { get; set; } = 5m;

    [ObservableProperty]
    public partial decimal? CapaciteMaxClasse { get; set; } = 60m;

    [ObservableProperty]
    public partial bool BlocageBulletinImpaye { get; set; } = true;

    [ObservableProperty]
    public partial string? SeuilErreur { get; set; }

    [ObservableProperty]
    public partial string? DelaiErreur { get; set; }

    [ObservableProperty]
    public partial string? CapaciteErreur { get; set; }

    partial void OnSeuilMoyennePassageChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampSeuil);

    partial void OnDelaiJustificationAbsenceJoursChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampDelai);

    partial void OnCapaciteMaxClasseChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampCapacite);

    partial void OnBlocageBulletinImpayeChanged(bool value) => SurSaisie(nameof(BlocageBulletinImpaye));

    /// <summary>Mode de matricule tel qu'enregistré : relu juste avant d'écrire, jamais modifié depuis cet écran.</summary>
    private bool _matriculeAutomatiqueEnregistre = true;

    // ---------- Textes d'honnêteté : ce que l'application applique vraiment aujourd'hui ----------

    public string AppliqueTexteSeuil => "Aucun traitement de l'application n'utilise encore ce seuil.";

    public string AppliqueTexteDelai => "Utilisé par les tableaux de bord pour repérer les absences à justifier. La saisie d'une justification ne le contrôle pas encore.";

    public string AppliqueTexteCapacite => "Aucune alerte n'est encore déclenchée quand une classe atteint ce nombre.";

    public string AppliqueTexteBlocage => "La génération du bulletin n'est pas encore bloquée en cas d'impayé.";

    // ---------- Chargement ----------

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var etablissement = await _etablissement.ObtenirEtablissementAsync(CancellationToken.None);

            _application = true;
            try
            {
                SeuilMoyennePassage = etablissement.SeuilMoyennePassage;
                DelaiJustificationAbsenceJours = etablissement.DelaiJustificationAbsenceJours;
                CapaciteMaxClasse = etablissement.CapaciteMaxClasse;
                BlocageBulletinImpaye = etablissement.BlocageBulletinSiImpaye;
                SeuilErreur = DelaiErreur = CapaciteErreur = null;
            }
            finally
            {
                _application = false;
            }

            _matriculeAutomatiqueEnregistre = etablissement.GenerationMatriculeAutomatique;
            _enregistre = Instantane();
        }, EchecChargement);
    }

    protected override void SurChargementTermine() => RecalculerEtat();

    // ---------- Droits et état du formulaire ----------

    public bool EstAutorise => GardeDroits.Autorise(CodesPermission.EtablissementModifier);

    public bool EstEnLectureSeule => !EstAutorise;

    public bool EstFormulaireModifiable => EstAutorise && !EstEnCoursChargement && !ChargementEchoue;

    // ---------- Suivi des modifications ----------

    [ObservableProperty]
    public partial bool AChangementsNonEnregistres { get; set; }

    private EtatEnregistre Instantane() => new(SeuilMoyennePassage, DelaiJustificationAbsenceJours, CapaciteMaxClasse, BlocageBulletinImpaye);

    private void RecalculerEtat()
    {
        AChangementsNonEnregistres = _enregistre is not null && Instantane() != _enregistre;
        OnPropertyChanged(nameof(EstFormulaireModifiable));
        EnregistrerReglesCommand.NotifyCanExecuteChanged();
        AnnulerModificationsCommand.NotifyCanExecuteChanged();
    }

    private void SurSaisie(string champ)
    {
        if (_application)
        {
            return;
        }

        // Un « enregistré avec succès » ne doit pas rester affiché après une nouvelle saisie.
        EffacerMessages();
        AfficherErreurs(champ);
        RecalculerEtat();
    }

    private ResultatValidation Evaluer() => ReglesParametresAcademiques.Valider(SeuilMoyennePassage, DelaiJustificationAbsenceJours, CapaciteMaxClasse);

    /// <summary>Affiche l'erreur du champ modifié (<c>champ</c>), ou de tous les champs si <c>null</c>.</summary>
    private ResultatValidation AfficherErreurs(string? champ)
    {
        var resultat = Evaluer();
        if (champ is null or ReglesParametresAcademiques.ChampSeuil)
            SeuilErreur = resultat.Erreur(ReglesParametresAcademiques.ChampSeuil);
        if (champ is null or ReglesParametresAcademiques.ChampDelai)
            DelaiErreur = resultat.Erreur(ReglesParametresAcademiques.ChampDelai);
        if (champ is null or ReglesParametresAcademiques.ChampCapacite)
            CapaciteErreur = resultat.Erreur(ReglesParametresAcademiques.ChampCapacite);
        return resultat;
    }

    /// <summary>Vrai si la barre d'enregistrement doit dire « vous avez des modifications non enregistrées » (et non un message de résultat).</summary>
    public bool AfficherTexteModificationsEnAttente => AChangementsNonEnregistres && MessageSucces is null && MessageErreur is null;

    partial void OnAChangementsNonEnregistresChanged(bool value) => OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente));

    protected override void SurChangementMessages() => OnPropertyChanged(nameof(AfficherTexteModificationsEnAttente));

    // ---------- Enregistrer / Annuler ----------

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnregistrerReglesCommand), nameof(AnnulerModificationsCommand))]
    public partial bool EstEnCoursEnregistrement { get; set; }

    private bool PeutEnregistrer() => EstFormulaireModifiable && AChangementsNonEnregistres && !EstEnCoursEnregistrement;

    [RelayCommand(CanExecute = nameof(PeutEnregistrer))]
    private async Task EnregistrerReglesAsync()
    {
        EffacerMessages();
        if (!AfficherErreurs(null).EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'enregistrer.");
            return;
        }

        EstEnCoursEnregistrement = true;
        try
        {
            // Le mode de matricule n'est pas modifiable d'ici : on reprend la valeur RÉELLEMENT enregistrée juste avant d'écrire.
            var courant = await _etablissement.ObtenirEtablissementAsync(CancellationToken.None);
            var instantane = Instantane();

            await _etablissement.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(
                instantane.Seuil!.Value, (int)instantane.Delai!.Value, (int)instantane.Capacite!.Value, instantane.Blocage,
                courant.GenerationMatriculeAutomatique), CancellationToken.None);

            var resume = DecrireModifications(_enregistre!, instantane);
            _enregistre = instantane;
            Reussir($"Les règles académiques sont enregistrées{resume}. Elles seront synchronisées avec le serveur automatiquement.");
        }
        catch (Exception ex)
        {
            var message = Traduire(ex, EchecEnregistrement);
            Echouer(message == EchecEnregistrement
                ? message
                : $"Les règles n'ont pas pu être enregistrées : {Phrase(message)} Vos modifications sont conservées à l'écran : vous pouvez réessayer.");
        }
        finally
        {
            EstEnCoursEnregistrement = false;
            RecalculerEtat();
        }
    }

    /// <summary>« : seuil de passage 12/20, capacité maximale 45 élèves » — uniquement ce qui a réellement changé.</summary>
    private static string DecrireModifications(EtatEnregistre avant, EtatEnregistre apres)
    {
        var morceaux = new List<string>();
        if (avant.Seuil != apres.Seuil)
            morceaux.Add($"seuil de passage {apres.Seuil?.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))}/20");
        if (avant.Delai != apres.Delai)
            morceaux.Add($"délai de justification {apres.Delai:0} jour{(apres.Delai > 1 ? "s" : string.Empty)}");
        if (avant.Capacite != apres.Capacite)
            morceaux.Add($"capacité maximale {apres.Capacite:0} élèves");
        if (avant.Blocage != apres.Blocage)
            morceaux.Add(apres.Blocage ? "blocage du bulletin en cas d'impayé activé" : "blocage du bulletin en cas d'impayé désactivé");

        return morceaux.Count == 0 ? string.Empty : " : " + string.Join(", ", morceaux);
    }

    private bool PeutAnnuler() => AChangementsNonEnregistres && !EstEnCoursEnregistrement && EstFormulaireModifiable;

    [RelayCommand(CanExecute = nameof(PeutAnnuler))]
    private void AnnulerModifications()
    {
        if (_enregistre is not { } etat)
        {
            return;
        }

        _application = true;
        try
        {
            SeuilMoyennePassage = etat.Seuil;
            DelaiJustificationAbsenceJours = etat.Delai;
            CapaciteMaxClasse = etat.Capacite;
            BlocageBulletinImpaye = etat.Blocage;
            SeuilErreur = DelaiErreur = CapaciteErreur = null;
        }
        finally
        {
            _application = false;
        }

        EffacerMessages();
        RecalculerEtat();
    }
}
