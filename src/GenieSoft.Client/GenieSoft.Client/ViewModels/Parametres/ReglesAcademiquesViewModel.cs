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
/// Section « Règles » de Paramètres &gt; Académique : seuil de passage, délai de justification d'une absence, blocage du bulletin
/// en cas d'impayé. La capacité maximale globale n'est plus proposée (RAPPORT.md §136) : chaque classe a sa propre capacité, contrôlée
/// à l'inscription ; la valeur enregistrée est renvoyée telle quelle, comme le mode de matricule. Refonte du 2026-10-15 (RAPPORT.md §96, Phase 1) :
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
public sealed partial class ReglesAcademiquesViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les règles académiques de l'établissement n'ont pas pu être chargées sur ce poste.";
    private const string EchecEnregistrement = "Les réglages n'ont pas pu être enregistrés sur ce poste. Vos modifications sont conservées à l'écran : vous pouvez réessayer.";

    private readonly IEtablissementRepository _etablissement;

    private sealed record EtatEnregistre(decimal? Seuil, decimal? Delai, bool Blocage, decimal? Conduite, decimal? CoefficientConduite);

    private EtatEnregistre? _enregistre;

    /// <summary>Vrai pendant qu'on applique un état (chargement, annulation) : ces changements ne sont pas des saisies à valider.</summary>
    private bool _application;

    public ReglesAcademiquesViewModel(IEtablissementRepository etablissement, IServiceMatricules? matricules = null,
        IServiceOrganisationEdt? organisationEdt = null)
    {
        _etablissement = etablissement;
        Organisation = organisationEdt is null ? null : new OrganisationEmploiDuTempsViewModel(organisationEdt);
        Numerotation = matricules is null ? null : new NumerotationMatriculeViewModel(matricules);
        _ = ChargerAsync();
    }

    /// <summary>Carte « Numérotation des matricules » (RAPPORT.md §139), avec son propre enregistrement. Null sans service (tests anciens) :
    /// la carte affiche alors le mode enregistré, sans pouvoir le changer.</summary>
    public NumerotationMatriculeViewModel? Numerotation { get; }

    public bool AUneNumerotation => Numerotation is not null;

    /// <summary>Carte « Emploi du temps » (RAPPORT.md §163) : le même toute l'année, ou différent chaque semaine. Null sans service (tests anciens).</summary>
    public OrganisationEmploiDuTempsViewModel? Organisation { get; }

    public bool AUneOrganisation => Organisation is not null;

    // ---------- Champs ----------

    [ObservableProperty]
    public partial decimal? SeuilMoyennePassage { get; set; } = 10m;

    [ObservableProperty]
    public partial decimal? DelaiJustificationAbsenceJours { get; set; } = 5m;

    [ObservableProperty]
    public partial bool BlocageBulletinImpaye { get; set; } = true;

    [ObservableProperty]
    public partial string? SeuilErreur { get; set; }

    [ObservableProperty]
    public partial string? DelaiErreur { get; set; }

    partial void OnSeuilMoyennePassageChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampSeuil);

    partial void OnDelaiJustificationAbsenceJoursChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampDelai);

    partial void OnBlocageBulletinImpayeChanged(bool value) => SurSaisie(nameof(BlocageBulletinImpaye));

    /// <summary>Note de conduite donnée d'office à chaque élève (spec 2026-11-06) ; vide : la conduite se note par des évaluations.</summary>
    [ObservableProperty]
    public partial decimal? NoteConduiteParDefaut { get; set; }

    [ObservableProperty]
    public partial string? NoteConduiteErreur { get; set; }

    partial void OnNoteConduiteParDefautChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampNoteConduite);

    /// <summary>Coefficient de cette conduite dans la moyenne générale ; 1 tant que l'école n'en a pas choisi.</summary>
    [ObservableProperty]
    public partial decimal? CoefficientConduite { get; set; } = 1m;

    [ObservableProperty]
    public partial string? CoefficientConduiteErreur { get; set; }

    partial void OnCoefficientConduiteChanged(decimal? value) => SurSaisie(ReglesParametresAcademiques.ChampCoefficientConduite);

    /// <summary>Mode de matricule tel qu'enregistré : relu juste avant d'écrire, jamais modifié depuis cet écran.</summary>
    private bool _matriculeAutomatiqueEnregistre = true;

    /// <summary>Capacité globale telle qu'enregistrée : n'est plus modifiable d'ici, renvoyée telle quelle.</summary>
    private int _capaciteEnregistree = ReglesParametresAcademiques.CapaciteMax;

    // ---------- Textes d'honnêteté : ce que l'application applique vraiment aujourd'hui ----------

    public string AppliqueTexteSeuil => "Utilisé par le conseil de classe pour proposer la décision de passage.";

    public string AppliqueTexteDelai => "Appliqué : au-delà de ce délai, une absence ne peut plus être justifiée, sauf par la direction (noté au journal d'audit). Les tableaux de bord s'en servent aussi pour repérer les absences à justifier.";

    public string AppliqueTexteConduite => "Appliqué aux bulletins : une ligne « Conduite » s'ajoute au-dessus du total et compte dans la moyenne générale ; le conseil de classe peut baisser la note avec un motif.";

    public string AppliqueTexteBlocage => "Appliqué à l'export et à l'impression des bulletins : un élève qui a une échéance échue non réglée en est retiré, avec le montant dû.";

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
                BlocageBulletinImpaye = etablissement.BlocageBulletinSiImpaye;
                NoteConduiteParDefaut = etablissement.NoteConduiteParDefaut;
                CoefficientConduite = etablissement.CoefficientConduite ?? 1m;
                SeuilErreur = DelaiErreur = NoteConduiteErreur = CoefficientConduiteErreur = null;
            }
            finally
            {
                _application = false;
            }

            _matriculeAutomatiqueEnregistre = etablissement.GenerationMatriculeAutomatique;
            _capaciteEnregistree = etablissement.CapaciteMaxClasse;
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

    private EtatEnregistre Instantane() =>
        new(SeuilMoyennePassage, DelaiJustificationAbsenceJours, BlocageBulletinImpaye, NoteConduiteParDefaut, CoefficientConduite);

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

    private ResultatValidation Evaluer() => ReglesParametresAcademiques.Valider(SeuilMoyennePassage, DelaiJustificationAbsenceJours, _capaciteEnregistree);

    /// <summary>Affiche l'erreur du champ modifié (<c>champ</c>), ou de tous les champs si <c>null</c>.</summary>
    private bool AfficherErreurs(string? champ)
    {
        var resultat = Evaluer();
        var conduite = ReglesParametresAcademiques.ValiderNoteConduiteParDefaut(NoteConduiteParDefaut);
        var coefficient = ReglesParametresAcademiques.ValiderCoefficientConduite(CoefficientConduite);
        if (champ is null or ReglesParametresAcademiques.ChampSeuil)
            SeuilErreur = resultat.Erreur(ReglesParametresAcademiques.ChampSeuil);
        if (champ is null or ReglesParametresAcademiques.ChampDelai)
            DelaiErreur = resultat.Erreur(ReglesParametresAcademiques.ChampDelai);
        if (champ is null or ReglesParametresAcademiques.ChampNoteConduite)
            NoteConduiteErreur = conduite.Erreur(ReglesParametresAcademiques.ChampNoteConduite);
        if (champ is null or ReglesParametresAcademiques.ChampCoefficientConduite)
            CoefficientConduiteErreur = coefficient.Erreur(ReglesParametresAcademiques.ChampCoefficientConduite);
        return resultat.EstValide && conduite.EstValide && coefficient.EstValide;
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
        if (!AfficherErreurs(null))
        {
            Echouer("Corrigez les champs signalés en rouge avant d'enregistrer.");
            return;
        }

        EstEnCoursEnregistrement = true;
        try
        {
            // Le mode de matricule et la capacité globale ne sont pas modifiables d'ici : on reprend la valeur RÉELLEMENT enregistrée juste avant d'écrire.
            var courant = await _etablissement.ObtenirEtablissementAsync(CancellationToken.None);
            var instantane = Instantane();

            await _etablissement.ModifierParametresAcademiquesAsync(new ModifierParametresAcademiquesEtablissementApiRequest(
                instantane.Seuil!.Value, (int)instantane.Delai!.Value, courant.CapaciteMaxClasse, instantane.Blocage,
                courant.GenerationMatriculeAutomatique, instantane.Conduite, instantane.CoefficientConduite), CancellationToken.None);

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

    /// <summary>« : seuil de passage 12/20, délai de justification 7 jours » — uniquement ce qui a réellement changé.</summary>
    private static string DecrireModifications(EtatEnregistre avant, EtatEnregistre apres)
    {
        var morceaux = new List<string>();
        if (avant.Seuil != apres.Seuil)
            morceaux.Add($"seuil de passage {apres.Seuil?.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))}/20");
        if (avant.Delai != apres.Delai)
            morceaux.Add($"délai de justification {apres.Delai:0} jour{(apres.Delai > 1 ? "s" : string.Empty)}");
        if (avant.Blocage != apres.Blocage)
            morceaux.Add(apres.Blocage ? "blocage du bulletin en cas d'impayé activé" : "blocage du bulletin en cas d'impayé désactivé");
        if (avant.Conduite != apres.Conduite)
            morceaux.Add(apres.Conduite is { } c
                ? $"note de conduite par défaut {c.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))}/20"
                : "note de conduite par défaut retirée");
        if (avant.CoefficientConduite != apres.CoefficientConduite)
            morceaux.Add($"coefficient de la conduite {(apres.CoefficientConduite ?? 1m).ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"))}");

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
            BlocageBulletinImpaye = etat.Blocage;
            NoteConduiteParDefaut = etat.Conduite;
            CoefficientConduite = etat.CoefficientConduite;
            SeuilErreur = DelaiErreur = NoteConduiteErreur = CoefficientConduiteErreur = null;
        }
        finally
        {
            _application = false;
        }

        EffacerMessages();
        RecalculerEtat();
    }
}
