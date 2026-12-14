using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Regles;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Section « Années scolaires » de Paramètres &gt; Académique : les années et, pour l'année sélectionnée, ses périodes de notation
/// (trimestres, semestres). Refonte du 2026-10-15 (RAPPORT.md §96, Phase 1) :
/// <list type="bullet">
/// <item>Les règles (libellé unique, dates cohérentes, aucun chevauchement entre années, périodes DANS les dates de l'année) vivent
/// dans le Domaine (<see cref="ReglesAnneeScolaire"/>, <see cref="ReglesPeriodeNotation"/>) : l'interface montre le même message que le service
/// local et le serveur, sous le champ concerné, dès la saisie.</item>
/// <item>L'ancien « Année scolaire active » (première ligne d'une liste triée, sans effet ailleurs) est remplacé par une liste où
/// chaque année affiche ses dates et un repère « En cours » déduit des dates du jour.</item>
/// <item>Les dates sont enregistrées comme des JOURS de calendrier (<see cref="DatesCalendaires"/>), plus comme des instants UTC qui
/// pouvaient reculer d'un jour.</item>
/// <item>Créer les périodes d'une année vide en un geste (3 trimestres ou 2 semestres, dates réparties).</item>
/// <item>Archiver une année ou une période encore utilisée est refusé, chiffres à l'appui, AVANT la demande de confirmation.</item>
/// </list>
/// </summary>
public sealed partial class AnneesScolairesViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les années scolaires n'ont pas pu être chargées sur ce poste.";
    private const string EchecAnnee = "L'année scolaire n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecPeriode = "La période de notation n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecArchivageAnnee = "L'archivage de l'année scolaire n'a pas pu aboutir. Rien n'a été modifié.";
    private const string EchecArchivagePeriode = "L'archivage de la période n'a pas pu aboutir. Rien n'a été modifié.";
    private const string EchecGeneration = "Les périodes n'ont pas pu être créées sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";

    private readonly IAnneeScolaireRepository _annees;
    private readonly IPeriodeNotationRepository _periodes;
    private readonly IServiceDependants _dependants;
    private readonly IServiceModal _modal;
    private readonly Func<Guid, string, string?, string?, CancellationToken, Task> _changerStatut;
    private readonly Func<Guid, string, DateTime, DateTime, CancellationToken, Task<BilanPassageAnnee>> _preparerSuivante;

    private List<PeriodeNotationApiDto> _toutesPeriodes = [];
    private readonly HashSet<string> _touchesAnnee = [];
    private readonly HashSet<string> _touchesPeriode = [];
    private bool _libelleSaisiParUtilisateur;
    private bool _application;

    public AnneesScolairesViewModel(
        IAnneeScolaireRepository annees, IPeriodeNotationRepository periodes, IServiceDependants? dependants = null, IServiceModal? modal = null,
        Func<Guid, string, string?, string?, CancellationToken, Task>? changerStatut = null,
        Func<Guid, string, DateTime, DateTime, CancellationToken, Task<BilanPassageAnnee>>? preparerSuivante = null)
    {
        _preparerSuivante = preparerSuivante ?? new ServicePassageAnneeLocal().PreparerAsync;
        _changerStatut = changerStatut ?? ChangerStatutEnLigneAsync;
        _annees = annees;
        _periodes = periodes;
        _dependants = dependants ?? new ServiceDependantsLocal();
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutCreerAnnee => GardeDroits.Autorise(CodesPermission.AnneeScolaireCreer);
    public bool PeutModifierAnnee => GardeDroits.Autorise(CodesPermission.AnneeScolaireModifier);
    public bool PeutArchiverAnnee => GardeDroits.Autorise(CodesPermission.AnneeScolaireArchiver);
    public bool PeutCreerPeriode => GardeDroits.Autorise(CodesPermission.PeriodeNotationCreer);
    public bool PeutModifierPeriode => GardeDroits.Autorise(CodesPermission.PeriodeNotationModifier);
    public bool PeutArchiverPeriode => GardeDroits.Autorise(CodesPermission.PeriodeNotationArchiver);

    /// <summary>Vrai si l'utilisateur ne peut rien modifier ici : la section l'explique plutôt que d'offrir des boutons qui échoueraient.</summary>
    public bool EstEnLectureSeule => !PeutCreerAnnee && !PeutModifierAnnee && !PeutArchiverAnnee
        && !PeutCreerPeriode && !PeutModifierPeriode && !PeutArchiverPeriode;

    /// <summary>Faux tant que les années n'ont pas été lues (ou si la lecture a échoué) : créer sans connaître l'existant exposerait à des doublons.</summary>
    public bool FormulairesModifiables => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouterAnnee => PeutCreerAnnee && FormulairesModifiables;

    public bool PeutAjouterPeriode => PeutCreerPeriode && FormulairesModifiables && AnneeSelectionnee is not null;

    protected override void SurChargementTermine() => NotifierEtats();

    private void NotifierEtats()
    {
        OnPropertyChanged(nameof(FormulairesModifiables));
        OnPropertyChanged(nameof(PeutAjouterAnnee));
        OnPropertyChanged(nameof(PeutAjouterPeriode));
        OnPropertyChanged(nameof(AjoutAnneeActif));
        OnPropertyChanged(nameof(AjoutPeriodeActif));
        OnPropertyChanged(nameof(PeutGenererPeriodes));
        OnPropertyChanged(nameof(AucuneAnnee));
        OnPropertyChanged(nameof(AnneeSelectionneeExiste));
        OnPropertyChanged(nameof(AucunePeriode));
        OnPropertyChanged(nameof(TitrePeriodes));
    }

    // ---------- Années ----------

    public ObservableCollection<LigneAnnee> Annees { get; } = [];

    public ObservableCollection<LignePeriode> Periodes { get; } = [];

    [ObservableProperty]
    public partial LigneAnnee? AnneeSelectionnee { get; set; }

    public bool AucuneAnnee => Annees.Count == 0 && !EstEnCoursChargement && !ChargementEchoue;

    public bool AnneeSelectionneeExiste => AnneeSelectionnee is not null;

    public bool AucunePeriode => AnneeSelectionnee is not null && Periodes.Count == 0;

    /// <summary>"Périodes pédagogiques", pas "Périodes de notation" (Point 1 de l'audit,
    /// 2026-10-19) : le mot "période" seul est partagé avec Paramètres &gt; Frais de
    /// scolarité (PeriodeFrais, une simple étiquette de catalogue sans dates) — deux concepts
    /// sans rapport (pédagogie vs facturation), la collision de vocabulaire laissait croire
    /// qu'ils étaient liés. Même renommage d'affichage côté Frais (PeriodesFraisView :
    /// "Rythmes de paiement"), aucun changement de modèle de données.</summary>
    public string TitrePeriodes => AnneeSelectionnee is null
        ? "Périodes pédagogiques"
        : $"Périodes pédagogiques de {AnneeSelectionnee.Libelle}";

    partial void OnAnneeSelectionneeChanged(LigneAnnee? value)
    {
        foreach (var ligne in Annees)
        {
            ligne.EstSelectionnee = ReferenceEquals(ligne, value);
        }

        RecalculerPeriodes();
        NotifierEtats();
        // Les messages d'avertissement d'une saisie en cours portent sur l'année précédemment sélectionnée.
        if (!_application)
        {
            ValiderPeriodeSaisie();
        }
    }

    [RelayCommand]
    private void SelectionnerAnnee(LigneAnnee? ligne)
    {
        if (ligne is not null)
        {
            AnneeSelectionnee = ligne;
        }
    }

    public override async Task ChargerAsync() => await ChargerEtSelectionnerAsync(null);

    private async Task ChargerEtSelectionnerAsync(Guid? idASelectionner)
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var annees = await _annees.ObtenirAnneesScolairesAsync(CancellationToken.None);
            _toutesPeriodes = (await _periodes.ObtenirPeriodesNotationAsync(CancellationToken.None)).ToList();

            var precedente = idASelectionner ?? AnneeSelectionnee?.Id;
            var aujourdhui = DateTime.Today;

            _application = true;
            try
            {
                Annees.Clear();
                foreach (var annee in annees.OrderByDescending(a => DatesCalendaires.Normaliser(a.DateDebut)))
                {
                    Annees.Add(new LigneAnnee(annee, aujourdhui));
                }

                AnneeSelectionnee = Annees.FirstOrDefault(a => a.Id == precedente)
                    ?? Annees.FirstOrDefault(a => a.EstEnCours)
                    ?? Annees.FirstOrDefault();
            }
            finally
            {
                _application = false;
            }

            ProposerAnneeSuivante();

            // Le setter ne notifie pas quand la sélection est identique : on force l'état dérivé.
            foreach (var ligne in Annees)
            {
                ligne.EstSelectionnee = ReferenceEquals(ligne, AnneeSelectionnee);
            }

            RecalculerPeriodes();
        }, EchecChargement);
    }

    private void RecalculerPeriodes()
    {
        Periodes.Clear();
        if (AnneeSelectionnee is { } annee)
        {
            foreach (var periode in _toutesPeriodes.Where(p => p.AnneeScolaireId == annee.Id).OrderBy(p => DatesCalendaires.Normaliser(p.DateDebut)))
            {
                Periodes.Add(new LignePeriode(periode));
            }
        }

        OnPropertyChanged(nameof(AucunePeriode));
        OnPropertyChanged(nameof(PeutGenererPeriodes));
    }

    // ---------- Création d'une année ----------

    [ObservableProperty]
    public partial string NouvelleAnneeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleAnneeDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvelleAnneeFin { get; set; }

    [ObservableProperty]
    public partial string? NouvelleAnneeLibelleErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvelleAnneeDebutErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvelleAnneeFinErreur { get; set; }

    /// <summary>Avertissement NON bloquant (durée inhabituelle, libellé qui ne correspond pas aux dates).</summary>
    [ObservableProperty]
    public partial string? NouvelleAnneeAvertissement { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutAnneeActif))]
    public partial bool EstEnCoursAjoutAnnee { get; set; }

    public bool AjoutAnneeActif => PeutAjouterAnnee && !EstEnCoursAjoutAnnee;

    partial void OnNouvelleAnneeLibelleChanged(string value)
    {
        if (_application)
        {
            return;
        }

        _libelleSaisiParUtilisateur = value.Length > 0;
        _touchesAnnee.Add(ReglesAnneeScolaire.ChampLibelle);
        ValiderAnneeSaisie();
    }

    partial void OnNouvelleAnneeDebutChanged(DateTimeOffset? value) => SurDateAnneeModifiee(ReglesAnneeScolaire.ChampDateDebut);

    partial void OnNouvelleAnneeFinChanged(DateTimeOffset? value) => SurDateAnneeModifiee(ReglesAnneeScolaire.ChampDateFin);

    private void SurDateAnneeModifiee(string champ)
    {
        if (_application)
        {
            return;
        }

        _touchesAnnee.Add(champ);

        // Le libellé se propose tout seul d'après les dates, tant que l'utilisateur ne l'a pas tapé lui-même.
        if (!_libelleSaisiParUtilisateur && NouvelleAnneeDebut is { } debut && NouvelleAnneeFin is { } fin)
        {
            _application = true;
            try
            {
                NouvelleAnneeLibelle = ReglesAnneeScolaire.SuggererLibelle(DatesCalendaires.DepuisSelecteur(debut), DatesCalendaires.DepuisSelecteur(fin));
            }
            finally
            {
                _application = false;
            }
        }

        ValiderAnneeSaisie();
    }

    private ResultatValidation EvaluerAnnee() => ReglesAnneeScolaire.Valider(
        NouvelleAnneeLibelle,
        NouvelleAnneeDebut is { } d ? DatesCalendaires.DepuisSelecteur(d) : null,
        NouvelleAnneeFin is { } f ? DatesCalendaires.DepuisSelecteur(f) : null,
        Annees.Select(a => new AnneeExistante(a.Id, a.Libelle, a.Annee.DateDebut, a.Annee.DateFin)).ToList(), aujourdHui: DateTime.UtcNow);

    private ResultatValidation ValiderAnneeSaisie()
    {
        var resultat = EvaluerAnnee();
        NouvelleAnneeLibelleErreur = _touchesAnnee.Contains(ReglesAnneeScolaire.ChampLibelle) ? resultat.Erreur(ReglesAnneeScolaire.ChampLibelle) : null;
        NouvelleAnneeDebutErreur = _touchesAnnee.Contains(ReglesAnneeScolaire.ChampDateDebut) ? resultat.Erreur(ReglesAnneeScolaire.ChampDateDebut) : null;
        NouvelleAnneeFinErreur = _touchesAnnee.Contains(ReglesAnneeScolaire.ChampDateFin) ? resultat.Erreur(ReglesAnneeScolaire.ChampDateFin) : null;
        NouvelleAnneeAvertissement = resultat.Erreurs.Count > 0 ? null
            : resultat.Avertissement(ReglesAnneeScolaire.ChampDateFin) ?? resultat.Avertissement(ReglesAnneeScolaire.ChampLibelle);
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterAnneeScolaireAsync()
    {
        if (!PeutAjouterAnnee)
        {
            return;
        }

        _touchesAnnee.UnionWith([ReglesAnneeScolaire.ChampLibelle, ReglesAnneeScolaire.ChampDateDebut, ReglesAnneeScolaire.ChampDateFin]);
        var resultat = ValiderAnneeSaisie();
        if (!resultat.EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant de créer l'année scolaire.");
            return;
        }

        EstEnCoursAjoutAnnee = true;
        EffacerMessages();
        try
        {
            var libelle = TexteNormalise.Nettoyer(NouvelleAnneeLibelle);
            var debut = DatesCalendaires.DepuisSelecteur(NouvelleAnneeDebut!.Value);
            var fin = DatesCalendaires.DepuisSelecteur(NouvelleAnneeFin!.Value);
            var id = await _annees.CreerAnneeScolaireAsync(new CreerAnneeScolaireApiRequest(libelle, debut, fin), CancellationToken.None);

            ReinitialiserFormulaireAnnee();
            await ChargerEtSelectionnerAsync(id);
            Reussir($"L'année scolaire {libelle} est créée. Ajoutez maintenant ses périodes de notation.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecAnnee));
        }
        finally
        {
            EstEnCoursAjoutAnnee = false;
        }
    }

    /// <summary>Formulaire vide : il propose l'année qui suit la plus récente (dates et libellé), libre par construction. Rien n'est marqué
    /// « touché » : aucune erreur ne s'affiche avant que l'utilisateur agisse, et le libellé suit encore les dates.</summary>
    private void ProposerAnneeSuivante()
    {
        if (NouvelleAnneeDebut is not null || NouvelleAnneeFin is not null || NouvelleAnneeLibelle.Length > 0) return;
        if (ReglesAnneeScolaire.Suivante(Annees.Select(a => new AnneeExistante(a.Id, a.Libelle, a.Annee.DateDebut, a.Annee.DateFin))) is not { } suivante) return;
        _application = true;
        try
        {
            NouvelleAnneeDebut = DatesCalendaires.VersSelecteur(suivante.Debut);
            NouvelleAnneeFin = DatesCalendaires.VersSelecteur(suivante.Fin);
            NouvelleAnneeLibelle = ReglesAnneeScolaire.SuggererLibelle(suivante.Debut, suivante.Fin);
        }
        finally
        {
            _application = false;
        }
    }

    private void ReinitialiserFormulaireAnnee()
    {
        _application = true;
        try
        {
            NouvelleAnneeLibelle = string.Empty;
            NouvelleAnneeDebut = null;
            NouvelleAnneeFin = null;
            NouvelleAnneeLibelleErreur = NouvelleAnneeDebutErreur = NouvelleAnneeFinErreur = NouvelleAnneeAvertissement = null;
        }
        finally
        {
            _application = false;
        }

        _libelleSaisiParUtilisateur = false;
        _touchesAnnee.Clear();
    }

    // ---------- Modifier / archiver une année ----------

    [RelayCommand]
    private async Task ModifierAnneeAsync(LigneAnnee? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutModifierAnnee)
        {
            Echouer(GardeDroits.MessageRefus("modifier une année scolaire"));
            return;
        }

        EffacerMessages();
        var enregistre = await _modal.OuvrirAsync(new ModifierAnneeScolaireViewModel(ligne.Annee, _annees));
        if (enregistre == true)
        {
            await ChargerEtSelectionnerAsync(ligne.Id);
            var courante = Annees.FirstOrDefault(a => a.Id == ligne.Id);
            Reussir($"L'année scolaire {courante?.Libelle ?? ligne.Libelle} est modifiée.");
        }
    }

    [RelayCommand]
    private async Task ArchiverAnneeAsync(LigneAnnee? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutArchiverAnnee)
        {
            Echouer(GardeDroits.MessageRefus("archiver une année scolaire"));
            return;
        }

        EffacerMessages();
        try
        {
            var dependants = await _dependants.PourAnneeAsync(ligne.Id, CancellationToken.None);
            if (dependants.EstBloquant)
            {
                Echouer(dependants.MessageAnnee(ligne.Libelle));
                return;
            }

            var nombrePeriodes = _toutesPeriodes.Count(p => p.AnneeScolaireId == ligne.Id);
            var avecPeriodes = nombrePeriodes == 0 ? string.Empty : nombrePeriodes == 1 ? ", ainsi que sa période de notation," : $", ainsi que ses {nombrePeriodes} périodes de notation,";
            var confirme = await _modal.ConfirmerAsync(
                "Archiver cette année scolaire ?",
                $"{ligne.Libelle}{avecPeriodes} sera archivée et ne sera plus proposée dans les listes.",
                ct => _annees.ArchiverAnneeScolaireAsync(ligne.Id, ct),
                texteConfirmer: "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"L'année scolaire {ligne.Libelle} est archivée.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecArchivageAnnee));
        }
    }

    // ---------- Travail 12b : statut de l'année (ouvrir / clôturer / rouvrir) ----------

    private const string EchecStatutAnnee = "Le statut de l'année n'a pas pu être changé. Vérifiez la connexion Internet puis réessayez : rien n'a été modifié.";

    /// <summary>RAPPORT §218 : referme une année rouverte ; elle reprend le statut de ses dates (clôturée).</summary>
    [RelayCommand]
    private Task CloturerAnneeAsync(LigneAnnee? ligne) => ChangerStatutAsync(ligne, "cloturer",
        "Refermer cette année ?", "{0} repassera en lecture seule sur tous les postes. Seuls les paiements du reste dû resteront possibles.",
        "Refermer", "L'année {0} est refermée : elle est de nouveau en lecture seule.");

    [RelayCommand]
    private Task RouvrirAnneeAsync(LigneAnnee? ligne) => ChangerStatutAsync(ligne, "rouvrir",
        "Rouvrir cette année ?", "{0} redeviendra modifiable. Le motif sera inscrit au journal d'audit.", "Rouvrir", "L'année {0} est rouverte. Le motif est enregistré au journal.");

    private async Task ChangerStatutAsync(LigneAnnee? ligne, string action, string titre, string corps, string bouton, string succes)
    {
        if (ligne is null) return;
        if (!PeutArchiverAnnee)
        {
            Echouer(GardeDroits.MessageRefus("changer le statut d'une année scolaire"));
            return;
        }

        string? motif = null;
        string? motDePasse = null;
        if (action == "rouvrir")
        {
            motif = ligne.MotifReouverture.Trim();
            if (motif.Length is < 5 or > 500)
            {
                Echouer("Indiquez pourquoi vous rouvrez cette année (entre 5 et 500 caractères).");
                return;
            }
            motDePasse = ligne.MotDePasseReouverture;
            if (string.IsNullOrEmpty(motDePasse))
            {
                Echouer("Retapez votre mot de passe pour rouvrir cette année.");
                return;
            }
        }

        EffacerMessages();
        try
        {
            var confirme = await _modal.ConfirmerAsync(titre, string.Format(corps, ligne.Libelle),
                ct => _changerStatut(ligne.Id, action, motif, motDePasse, ct), texteConfirmer: bouton, destructif: action == "cloturer");
            if (!confirme) return;

            await ChargerAsync();
            Reussir(string.Format(succes, ligne.Libelle));
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecStatutAnnee));
        }
    }

    /// <summary>Appel réseau (le serveur décide du statut), puis synchronisation pour ramener le statut sur ce poste.</summary>
    private static async Task ChangerStatutEnLigneAsync(Guid id, string action, string? motif, string? motDePasse, CancellationToken ct)
    {
        // Une année préparée sur ce poste n'existe sur le serveur qu'après l'envoi : on synchronise d'abord.
        try
        {
            await GenieSoft.Client.Composition.ConteneurApplication.Fournisseur
                .GetRequiredService<ServiceSynchronisationArrierePlan>().SynchroniserMaintenantAsync(ct);
        }
        catch (Exception)
        {
            // Hors ligne ou synchro en échec : l'appel ci-dessous dira clairement ce qui manque.
        }

        await new ServiceAnneesScolaires().ChangerStatutAsync(id, action, motif, ct, motDePasse);
        try
        {
            await GenieSoft.Client.Composition.ConteneurApplication.Fournisseur
                .GetRequiredService<ServiceSynchronisationArrierePlan>().SynchroniserMaintenantAsync(ct);
            await AnneeActive.ChargerAsync(GenieSoft.Client.Composition.ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>(), ct);
        }
        catch (Exception)
        {
            // Le changement est fait sur le serveur ; le poste le recevra au prochain cycle de synchronisation.
        }
    }

    // ---------- Travail 12d : préparer l'année suivante ----------

    private const string EchecPassageAnnee = "L'année suivante n'a pas pu être préparée. Rien n'a été créé : réessayez.";

    /// <summary>Libellé proposé : « 2026-2027 » devient « 2027-2028 » ; sinon le libellé suivi de « (suivante) ».</summary>
    public static string LibelleSuivant(string libelle)
    {
        var m = System.Text.RegularExpressions.Regex.Match(libelle.Trim(), @"^(\d{4})\s*[-/]\s*(\d{4})$");
        return m.Success
            ? $"{int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) + 1}-{int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) + 1}"
            : $"{libelle.Trim()} (suivante)";
    }

    [RelayCommand]
    private async Task PreparerAnneeSuivanteAsync(LigneAnnee? ligne)
    {
        if (ligne is null) return;
        if (!PeutCreerAnnee)
        {
            Echouer(GardeDroits.MessageRefus("préparer l'année suivante"));
            return;
        }

        EffacerMessages();
        var libelle = LibelleSuivant(ligne.Libelle);
        var debut = ligne.Annee.DateDebut.AddYears(1);
        var fin = ligne.Annee.DateFin.AddYears(1);
        BilanPassageAnnee? bilan = null;
        try
        {
            var confirme = await _modal.ConfirmerAsync("Préparer l'année suivante ?",
                $"L'année {libelle} ({debut:dd/MM/yyyy} – {fin:dd/MM/yyyy}) sera créée « En préparation » avec les mêmes classes (vides) et les mêmes périodes de notation que {ligne.Libelle}. "
                + $"{ligne.Libelle} n'est pas modifiée. Vous pourrez ajuster les dates, puis ouvrir la nouvelle année quand elle sera prête.",
                async ct => bilan = await _preparerSuivante(ligne.Id, libelle, debut, fin, ct), texteConfirmer: "Préparer");
            if (!confirme || bilan is null) return;

            await ChargerAsync();
            Reussir($"L'année {bilan.Libelle} est prête : {bilan.NombreClasses} classe(s) et {bilan.NombrePeriodes} période(s) créées. Ouvrez-la quand vous voulez la mettre en service.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecPassageAnnee));
        }
    }

    // ---------- Création d'une période ----------

    [ObservableProperty]
    public partial string NouvellePeriodeNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTimeOffset? NouvellePeriodeDebut { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NouvellePeriodeFin { get; set; }

    [ObservableProperty]
    public partial string? NouvellePeriodeNomErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvellePeriodeDebutErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvellePeriodeFinErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvellePeriodeAvertissement { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutPeriodeActif))]
    public partial bool EstEnCoursAjoutPeriode { get; set; }

    public bool AjoutPeriodeActif => PeutAjouterPeriode && !EstEnCoursAjoutPeriode;

    partial void OnNouvellePeriodeNomChanged(string value) => SurPeriodeModifiee(ReglesPeriodeNotation.ChampNom);

    partial void OnNouvellePeriodeDebutChanged(DateTimeOffset? value) => SurPeriodeModifiee(ReglesPeriodeNotation.ChampDateDebut);

    partial void OnNouvellePeriodeFinChanged(DateTimeOffset? value) => SurPeriodeModifiee(ReglesPeriodeNotation.ChampDateFin);

    private void SurPeriodeModifiee(string champ)
    {
        if (_application)
        {
            return;
        }

        _touchesPeriode.Add(champ);
        ValiderPeriodeSaisie();
    }

    private ResultatValidation EvaluerPeriode() => ReglesPeriodeNotation.Valider(
        NouvellePeriodeNom,
        NouvellePeriodeDebut is { } d ? DatesCalendaires.DepuisSelecteur(d) : null,
        NouvellePeriodeFin is { } f ? DatesCalendaires.DepuisSelecteur(f) : null,
        AnneeSelectionnee is { } a ? new BornesAnnee(a.Libelle, a.Annee.DateDebut, a.Annee.DateFin) : null,
        Periodes.Select(p => new PeriodeExistante(p.Id, p.Nom, p.Periode.DateDebut, p.Periode.DateFin)).ToList());

    private ResultatValidation ValiderPeriodeSaisie()
    {
        var resultat = EvaluerPeriode();
        NouvellePeriodeNomErreur = _touchesPeriode.Contains(ReglesPeriodeNotation.ChampNom) ? resultat.Erreur(ReglesPeriodeNotation.ChampNom) : null;
        NouvellePeriodeDebutErreur = _touchesPeriode.Contains(ReglesPeriodeNotation.ChampDateDebut) ? resultat.Erreur(ReglesPeriodeNotation.ChampDateDebut) : null;
        NouvellePeriodeFinErreur = _touchesPeriode.Contains(ReglesPeriodeNotation.ChampDateFin) ? resultat.Erreur(ReglesPeriodeNotation.ChampDateFin) : null;
        NouvellePeriodeAvertissement = resultat.Erreurs.Count > 0 ? null
            : resultat.Avertissement(ReglesPeriodeNotation.ChampDateDebut) ?? resultat.Avertissement(ReglesPeriodeNotation.ChampDateFin);
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterPeriodeAsync()
    {
        if (!PeutAjouterPeriode || AnneeSelectionnee is not { } annee)
        {
            return;
        }

        _touchesPeriode.UnionWith([ReglesPeriodeNotation.ChampNom, ReglesPeriodeNotation.ChampDateDebut, ReglesPeriodeNotation.ChampDateFin]);
        var resultat = ValiderPeriodeSaisie();
        if (!resultat.EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'ajouter la période.");
            return;
        }

        EstEnCoursAjoutPeriode = true;
        EffacerMessages();
        try
        {
            var nom = TexteNormalise.Nettoyer(NouvellePeriodeNom);
            var debut = DatesCalendaires.DepuisSelecteur(NouvellePeriodeDebut!.Value);
            var fin = DatesCalendaires.DepuisSelecteur(NouvellePeriodeFin!.Value);
            await _periodes.CreerPeriodeNotationAsync(new CreerPeriodeNotationApiRequest(annee.Id, nom, debut, fin), CancellationToken.None);

            ReinitialiserFormulairePeriode();
            await ChargerEtSelectionnerAsync(annee.Id);
            Reussir($"La période « {nom} » est enregistrée ({ReglesAnneeScolaire.Formater(debut)} – {ReglesAnneeScolaire.Formater(fin)}).");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecPeriode));
        }
        finally
        {
            EstEnCoursAjoutPeriode = false;
        }
    }

    private void ReinitialiserFormulairePeriode()
    {
        _application = true;
        try
        {
            NouvellePeriodeNom = string.Empty;
            NouvellePeriodeDebut = null;
            NouvellePeriodeFin = null;
            NouvellePeriodeNomErreur = NouvellePeriodeDebutErreur = NouvellePeriodeFinErreur = NouvellePeriodeAvertissement = null;
        }
        finally
        {
            _application = false;
        }

        _touchesPeriode.Clear();
    }

    // ---------- Générer les périodes d'une année vide ----------

    public bool PeutGenererPeriodes => PeutAjouterPeriode && Periodes.Count == 0;

    /// <param name="gabarit">« trimestres » (3 périodes) ou « semestres » (2 périodes).</param>
    [RelayCommand]
    private async Task GenererPeriodesAsync(string? gabarit)
    {
        if (!PeutGenererPeriodes || AnneeSelectionnee is not { } annee)
        {
            return;
        }

        var semestres = string.Equals(gabarit, "semestres", StringComparison.OrdinalIgnoreCase);
        var nombre = semestres ? 2 : 3;
        var nomGabarit = semestres ? "Semestre" : "Trimestre";
        var debut = DatesCalendaires.Normaliser(annee.Annee.DateDebut);
        var fin = DatesCalendaires.Normaliser(annee.Annee.DateFin);
        var total = (int)(fin - debut).TotalDays + 1;

        EstEnCoursAjoutPeriode = true;
        EffacerMessages();
        var creees = 0;
        try
        {
            for (var i = 0; i < nombre; i++)
            {
                var jourDebut = debut.AddDays(total * i / nombre);
                var jourFin = i == nombre - 1 ? fin : debut.AddDays(total * (i + 1) / nombre - 1);
                await _periodes.CreerPeriodeNotationAsync(
                    new CreerPeriodeNotationApiRequest(annee.Id, $"{nomGabarit} {i + 1}",
                        DatesCalendaires.Enregistrable(jourDebut), DatesCalendaires.Enregistrable(jourFin)),
                    CancellationToken.None);
                creees++;
            }

            await ChargerEtSelectionnerAsync(annee.Id);
            Reussir($"{nombre} {nomGabarit.ToLowerInvariant()}s sont créés pour {annee.Libelle}. Ajustez leurs dates si besoin.");
        }
        catch (Exception ex)
        {
            await ChargerEtSelectionnerAsync(annee.Id);
            Echouer(creees == 0
                ? Traduire(ex, EchecGeneration)
                : $"{creees} période(s) sur {nombre} ont été créées, puis : {Phrase(Traduire(ex, EchecGeneration))} Ajoutez les autres à la main.");
        }
        finally
        {
            EstEnCoursAjoutPeriode = false;
        }
    }

    // ---------- Modifier / archiver une période ----------

    [RelayCommand]
    private async Task ModifierPeriodeAsync(LignePeriode? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutModifierPeriode)
        {
            Echouer(GardeDroits.MessageRefus("modifier une période de notation"));
            return;
        }

        EffacerMessages();
        var enregistre = await _modal.OuvrirAsync(new ModifierPeriodeNotationViewModel(ligne.Periode, _periodes));
        if (enregistre == true)
        {
            await ChargerEtSelectionnerAsync(AnneeSelectionnee?.Id);
            Reussir($"La période « {ligne.Nom} » est modifiée.");
        }
    }

    [RelayCommand]
    private async Task ArchiverPeriodeAsync(LignePeriode? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutArchiverPeriode)
        {
            Echouer(GardeDroits.MessageRefus("archiver une période de notation"));
            return;
        }

        EffacerMessages();
        try
        {
            var dependants = await _dependants.PourPeriodeAsync(ligne.Id, CancellationToken.None);
            if (dependants.EstBloquant)
            {
                Echouer(dependants.MessagePeriode(ligne.Nom));
                return;
            }

            var confirme = await _modal.ConfirmerAsync(
                "Archiver cette période ?",
                $"La période « {ligne.Nom} » sera archivée et ne sera plus proposée dans les listes.",
                ct => _periodes.ArchiverPeriodeNotationAsync(ligne.Id, ct),
                texteConfirmer: "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerEtSelectionnerAsync(AnneeSelectionnee?.Id);
                Reussir($"La période « {ligne.Nom} » est archivée.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecArchivagePeriode));
        }
    }
}
