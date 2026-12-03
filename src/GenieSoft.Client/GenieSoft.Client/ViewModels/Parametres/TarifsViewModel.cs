using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Section « Tarifs » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : une MATRICE niveaux de classe × types de frais pour la période choisie.
/// <list type="bullet">
/// <item>Le montant est la donnée principale, affiché en grand ; une case vide dit « — » et se définit d'un clic (édition en ligne : Entrée enregistre,
/// Échap annule). Un bandeau dit combien de cases n'ont pas de tarif.</item>
/// <item>Le NIVEAU est obligatoire : chaque niveau a son propre tarif, visible. L'ancienne grille « tous niveaux » (repli silencieux) ne se crée plus ;
/// « Appliquer à tous les niveaux » écrit un tarif par niveau, sans toucher à ceux qui existent.</item>
/// <item>Le SECTEUR n'est plus un champ : il est toujours celui de l'établissement (le montant n'est retrouvé qu'avec lui). Le TYPE D'ENSEIGNEMENT est
/// automatique quand l'établissement n'en active qu'un ; il ne devient un sélecteur de vue (Général | Professionnel) que s'il en active deux.</item>
/// <item>Les anciens tarifs qui ne figurent pas dans la matrice (sans niveau, secteur différent de l'établissement…) sont listés à part, avec le motif, et se
/// convertissent ou se retirent explicitement : jamais de suppression silencieuse.</item>
/// </list>
/// Les données sont relues à chaque affichage de la section : un niveau ou un type ajouté ailleurs apparaît sans rouvrir Paramètres.
/// </summary>
public sealed partial class TarifsViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les tarifs n'ont pas pu être chargés sur ce poste. Vos données sont conservées ; réessayez.";
    private const string EchecEnregistrement = "Le tarif n'a pas pu être enregistré sur ce poste. Vos données sont conservées ; réessayez.";
    private const string EchecModification = "Le montant n'a pas pu être modifié sur ce poste. Rien n'a été changé ; réessayez.";
    private const string EchecRetrait = "Le tarif n'a pas pu être retiré. Rien n'a été modifié.";
    private const string EchecLot = "L'opération n'a pas pu aller à son terme sur ce poste. Réessayez ; les tarifs déjà enregistrés sont conservés.";
    private const string EchecConversion = "L'ancien tarif n'a pas pu être converti. Rien n'a été retiré.";

    private readonly ITypeFraisRepository _types;
    private readonly IPeriodeFraisRepository _periodes;
    private readonly IGrilleTarifaireRepository _grilles;
    private readonly INiveauClasseRepository _niveaux;
    private readonly IEtablissementRepository _etablissement;
    private readonly IEtablissementTypeEnseignementRepository _typesEnseignement;
    private readonly IServiceModal _modal;

    private IReadOnlyList<GrilleTarifaireApiDto> _toutes = [];
    private IReadOnlyList<TypeFraisApiDto> _typesActifs = [];
    private IReadOnlyList<PeriodeFraisApiDto> _periodesActives = [];
    private IReadOnlyList<NiveauClasseApiDto> _niveauxTries = [];
    private IReadOnlyList<TypeEnseignementApi> _typesEnseignementActifs = [];
    private SecteurApi _secteur = SecteurApi.Prive;
    private Guid? _periodeId;
    private CelluleTarif? _enEdition;

    public TarifsViewModel(
        ITypeFraisRepository types, IPeriodeFraisRepository periodes, IGrilleTarifaireRepository grilles, INiveauClasseRepository niveaux,
        IEtablissementRepository etablissement, IEtablissementTypeEnseignementRepository typesEnseignement, IServiceModal? modal = null)
    {
        _types = types;
        _periodes = periodes;
        _grilles = grilles;
        _niveaux = niveaux;
        _etablissement = etablissement;
        _typesEnseignement = typesEnseignement;
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutCreer => GardeDroits.Autorise(CodesPermission.GrilleTarifaireCreer) && GardeDroits.Autorise(CodesPermission.FraisParametrer);

    public bool PeutModifier => GardeDroits.Autorise(CodesPermission.GrilleTarifaireModifier) && GardeDroits.Autorise(CodesPermission.FraisParametrer);

    public bool PeutArchiver => GardeDroits.Autorise(CodesPermission.GrilleTarifaireArchiver) && GardeDroits.Autorise(CodesPermission.FraisParametrer);

    public bool EstEnLectureSeule => !PeutCreer && !PeutModifier && !PeutArchiver;

    // ---------- Données affichées ----------

    /// <summary>Une colonne par type de frais actif.</summary>
    public ObservableCollection<ColonneTarif> Colonnes { get; } = [];

    /// <summary>Une ligne par niveau de classe (par cycle, puis par nom).</summary>
    public ObservableCollection<LigneNiveauTarifs> Lignes { get; } = [];

    /// <summary>Les périodes actives, en pastilles au-dessus de la matrice.</summary>
    public ObservableCollection<ChoixPeriode> Periodes { get; } = [];

    public ObservableCollection<LigneAncienTarif> AnciensTarifs { get; } = [];

    [ObservableProperty]
    public partial string PeriodeNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AucunNiveau { get; set; }

    [ObservableProperty]
    public partial bool AucunType { get; set; }

    [ObservableProperty]
    public partial bool AucunePeriode { get; set; }

    /// <summary>Vrai si la matrice peut s'afficher : il y a au moins un niveau, un type et une période.</summary>
    [ObservableProperty]
    public partial bool MatriceDisponible { get; set; }

    [ObservableProperty]
    public partial bool ADesAnciensTarifs { get; set; }

    [ObservableProperty]
    public partial string AnciensTarifsTitre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CouvertureTexte { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool CouvertureComplete { get; set; }

    /// <summary>Vrai s'il existe au moins une case sans tarif : l'écran affiche alors le bandeau d'avertissement plutôt que celui de réussite.</summary>
    [ObservableProperty]
    public partial bool CouvertureIncomplete { get; set; }

    /// <summary>Largeur minimale de la matrice : au-delà, elle défile horizontalement plutôt que d'écraser les montants.</summary>
    [ObservableProperty]
    public partial double LargeurMatrice { get; set; }

    /// <summary>Vrai seulement si l'établissement active les DEUX types d'enseignement : le sélecteur Général | Professionnel apparaît alors.</summary>
    [ObservableProperty]
    public partial bool AfficherChoixTypeEnseignement { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VueGenerale))]
    public partial bool VueProfessionnelle { get; set; }

    public bool VueGenerale => !VueProfessionnelle;

    /// <summary>Le type d'enseignement dont la matrice affiche les tarifs : celui de l'établissement s'il n'en active qu'un, sinon la vue choisie.</summary>
    private TypeEnseignementApi TypeEnseignementEffectif => _typesEnseignementActifs.Count switch
    {
        1 => _typesEnseignementActifs[0],
        > 1 => VueProfessionnelle ? TypeEnseignementApi.Professionnel : TypeEnseignementApi.General,
        _ => TypeEnseignementApi.General,
    };

    [RelayCommand]
    private void AfficherVueGenerale()
    {
        VueProfessionnelle = false;
        Reconstruire();
    }

    [RelayCommand]
    private void AfficherVueProfessionnelle()
    {
        VueProfessionnelle = true;
        Reconstruire();
    }

    private void SelectionnerPeriode(ChoixPeriode choix)
    {
        _periodeId = choix.Periode.Id;
        Reconstruire();
    }

    // ---------- Chargement ----------

    private static int OrdreCycle(CycleApi cycle) => cycle == CycleApi.Prescolaire ? 0 : (int)cycle + 1;

    private static string LibelleCycle(CycleApi cycle) => cycle switch
    {
        CycleApi.Prescolaire => "Jardin d'enfants",
        CycleApi.Primaire => "Primaire",
        CycleApi.College => "Collège",
        CycleApi.Lycee => "Lycée",
        _ => cycle.ToString(),
    };

    // Deux chargements simultanés (celui de l'ouverture et celui de l'entrée dans l'onglet) videraient et rempliraient la matrice l'un par-dessus l'autre.
    private readonly SemaphoreSlim _chargement = new(1, 1);

    public override async Task ChargerAsync()
    {
        await _chargement.WaitAsync();
        try
        {
            await ChargerInterneAsync();
        }
        finally
        {
            _chargement.Release();
        }
    }

    private async Task ChargerInterneAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var ct = CancellationToken.None;
            var types = await _types.ObtenirTypesFraisAsync(ct);
            var periodes = await _periodes.ObtenirPeriodesFraisAsync(ct);
            var niveaux = await _niveaux.ObtenirNiveauxClassesAsync(ct);
            var grilles = await _grilles.ObtenirGrillesTarifairesAsync(ct);
            var etablissement = await _etablissement.ObtenirEtablissementAsync(ct);
            var typesActifs = await _typesEnseignement.ObtenirTypesEnseignementActifsAsync(ct);

            _typesActifs = types.Where(t => !t.EstArchive).OrderBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            _periodesActives = periodes.Where(p => !p.EstArchive).OrderBy(p => p.Libelle, StringComparer.CurrentCultureIgnoreCase).ToList();
            _niveauxTries = niveaux.OrderBy(n => OrdreCycle(n.Cycle)).ThenBy(n => n.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
            _toutes = grilles;
            _secteur = etablissement.Secteur;
            _typesEnseignementActifs = typesActifs.Select(t => t.TypeEnseignement).Distinct().OrderBy(t => t).ToList();

            if (_periodeId is null || _periodesActives.All(p => p.Id != _periodeId))
            {
                _periodeId = _periodesActives.FirstOrDefault()?.Id;
            }

            Reconstruire();
        }, EchecChargement);
    }

    // ---------- Matrice ----------

    private static string Pluriel(int nombre, string singulier, string pluriel) => nombre > 1 ? pluriel : singulier;

    /// <summary>Reconstruit tout ce qui s'affiche à partir des données déjà chargées (changement de période ou de vue : aucune nouvelle lecture).</summary>
    private void Reconstruire()
    {
        _enEdition = null;
        var typeEnseignement = TypeEnseignementEffectif;
        var periode = _periodesActives.FirstOrDefault(p => p.Id == _periodeId);

        Periodes.Clear();
        foreach (var p in _periodesActives)
        {
            Periodes.Add(new ChoixPeriode(p, p.Id == _periodeId, SelectionnerPeriode));
        }

        Colonnes.Clear();
        Lignes.Clear();
        PeriodeNom = periode?.Libelle ?? string.Empty;

        AucunNiveau = _niveauxTries.Count == 0;
        AucunType = _typesActifs.Count == 0;
        AucunePeriode = _periodesActives.Count == 0;
        MatriceDisponible = !AucunNiveau && !AucunType && !AucunePeriode;
        AfficherChoixTypeEnseignement = _typesEnseignementActifs.Count > 1;

        // Un type payé une seule fois par an n'a de colonne que dans la période annuelle (PeriodesDuType) : ni case, ni « sans tarif » ailleurs.
        List<TypeFraisApiDto> typesPeriode = periode is null ? [] : _typesActifs.Where(t => PeriodesDuType.Contient(t, _periodesActives, periode.Id)).ToList();

        if (MatriceDisponible && periode is not null)
        {
            foreach (var type in typesPeriode)
            {
                Colonnes.Add(new ColonneTarif(type, PeutCreer, AppliquerATousAsync));
            }

            foreach (var niveau in _niveauxTries)
            {
                var cellules = typesPeriode.Select(type =>
                {
                    var grille = _toutes.FirstOrDefault(g =>
                        g.NiveauClasseId == niveau.Id && g.TypeFraisId == type.Id && g.PeriodeFraisId == periode.Id
                        && g.Secteur == _secteur && g.TypeEnseignement == typeEnseignement);

                    return new CelluleTarif(
                        niveau, type, grille, peutEcrire: grille is null ? PeutCreer : PeutModifier, peutRetirer: PeutArchiver,
                        Commencer, ValiderAsync, Annuler, RetirerAsync);
                }).ToList();

                Lignes.Add(new LigneNiveauTarifs(niveau, LibelleCycle(niveau.Cycle), cellules, PeutCreer, CopierDepuisNiveauAsync));
            }
        }

        LargeurMatrice = 200 + (Colonnes.Count * 150);

        var total = Lignes.Sum(l => l.Cellules.Count);
        var sansTarif = Lignes.Sum(l => l.NombreSansTarif);
        CouvertureComplete = total > 0 && sansTarif == 0;
        CouvertureIncomplete = total > 0 && sansTarif > 0;
        CouvertureTexte = total == 0
            ? string.Empty
            : sansTarif == 0
                ? $"Tous les niveaux ont un tarif pour « {PeriodeNom} »."
                : $"{sansTarif} {Pluriel(sansTarif, "case", "cases")} sans tarif sur {total} pour « {PeriodeNom} ». Cliquez sur « + » pour {Pluriel(sansTarif, "la", "les")} définir.";

        ReconstruireAnciensTarifs();
    }

    private void ReconstruireAnciensTarifs()
    {
        AnciensTarifs.Clear();
        foreach (var grille in _toutes.OrderBy(g => g.TypeFraisNom, StringComparer.CurrentCultureIgnoreCase).ThenBy(g => g.PeriodeFraisLibelle, StringComparer.CurrentCultureIgnoreCase))
        {
            var ligne = ConstruireAncienTarif(grille);
            if (ligne is not null)
            {
                AnciensTarifs.Add(ligne);
            }
        }

        ADesAnciensTarifs = AnciensTarifs.Count > 0;
        AnciensTarifsTitre = $"{AnciensTarifs.Count} ancien{(AnciensTarifs.Count > 1 ? "s" : string.Empty)} tarif{(AnciensTarifs.Count > 1 ? "s" : string.Empty)} à vérifier";
    }

    /// <summary>Un tarif est « ancien » (absent de la matrice) s'il n'a pas de niveau, ou s'il ne s'appliquerait à aucune classe, ou si son type, sa période ou
    /// son niveau n'est plus actif. Renvoie null pour un tarif normal.</summary>
    private LigneAncienTarif? ConstruireAncienTarif(GrilleTarifaireApiDto grille)
    {
        var raisons = new List<string>();
        string? impossible = null;

        if (grille.NiveauClasseId is null)
        {
            raisons.Add("Sans niveau de classe");
        }
        else if (_niveauxTries.All(n => n.Id != grille.NiveauClasseId))
        {
            raisons.Add("Niveau de classe introuvable");
            impossible = "Son niveau de classe n'existe plus.";
        }

        if (grille.Secteur != _secteur)
        {
            raisons.Add("Secteur différent de votre établissement : ne s'applique à aucune classe");
        }

        if (_typesEnseignementActifs.Count > 0 && !_typesEnseignementActifs.Contains(grille.TypeEnseignement))
        {
            raisons.Add("Type d'enseignement non activé");
            impossible ??= "Ce type d'enseignement n'est pas activé pour votre établissement.";
        }

        if (_typesActifs.All(t => t.Id != grille.TypeFraisId))
        {
            raisons.Add("Type de frais archivé");
            impossible ??= "Son type de frais est archivé : restaurez-le d'abord, ou retirez ce tarif.";
        }

        if (_periodesActives.All(p => p.Id != grille.PeriodeFraisId))
        {
            raisons.Add("Période archivée");
            impossible ??= "Sa période est archivée : restaurez-la d'abord, ou retirez ce tarif.";
        }
        else if (_typesActifs.FirstOrDefault(t => t.Id == grille.TypeFraisId) is { } type && !PeriodesDuType.Contient(type, _periodesActives, grille.PeriodeFraisId))
        {
            var annuelle = PeriodesDuType.Pour(type, _periodesActives).FirstOrDefault()?.Libelle;
            raisons.Add("Type payé une seule fois par an : ce tarif n'est pas sur la période annuelle");
            impossible ??= $"Ce type se paie une seule fois par an : fixez son tarif dans « {annuelle} », puis retirez celui-ci.";
        }

        return raisons.Count == 0
            ? null
            : new LigneAncienTarif(grille, raisons, impossible, PeutCreer && PeutArchiver, PeutArchiver, ConvertirAsync, RetirerAncienAsync);
    }

    // ---------- Édition en ligne d'une case ----------

    private void Commencer(CelluleTarif cellule)
    {
        EffacerMessages();
        _enEdition?.FermerEdition();
        _enEdition = cellule;
        cellule.OuvrirEdition();
    }

    private void Annuler(CelluleTarif cellule)
    {
        cellule.FermerEdition();
        if (ReferenceEquals(_enEdition, cellule))
        {
            _enEdition = null;
        }
    }

    private Task<Guid> CreerTarifAsync(Guid niveauId, Guid typeId, decimal montant) =>
        _grilles.CreerGrilleTarifaireAsync(
            new CreerGrilleTarifaireApiRequest(typeId, _periodeId ?? Guid.Empty, _secteur, TypeEnseignementEffectif, montant, niveauId),
            CancellationToken.None);

    private async Task ValiderAsync(CelluleTarif cellule)
    {
        if (cellule.EstEnCours)
        {
            return;
        }

        decimal? lu = MontantsFcfa.TryAnalyser(cellule.Brouillon, out var montant) ? montant : null;
        var verdict = ReglesTarif.ValiderMontant(lu);
        if (!verdict.EstValide)
        {
            cellule.Erreur = verdict.Erreur(ReglesTarif.ChampMontant);
            return;
        }

        if (lu == cellule.Montant)
        {
            Annuler(cellule);
            return;
        }

        var nouveau = lu!.Value;
        var ancien = cellule.Montant;
        var periode = PeriodeNom;

        cellule.EstEnCours = true;
        cellule.Erreur = null;
        EffacerMessages();
        try
        {
            if (cellule.GrilleId is { } id)
            {
                await _grilles.ModifierGrilleTarifaireAsync(id, new ModifierGrilleTarifaireApiRequest(nouveau), CancellationToken.None);
            }
            else
            {
                await CreerTarifAsync(cellule.NiveauId, cellule.TypeId, nouveau);
            }

            await ChargerAsync();

            var alerte = verdict.Avertissement(ReglesTarif.ChampMontant);
            var message = ancien is { } a
                ? $"Tarif de {cellule.NiveauNom} modifié : {MontantsFcfa.Formater(a)} → {MontantsFcfa.Formater(nouveau)} (« {cellule.TypeNom} », {periode}). Il s'applique aux nouveaux frais ; les frais déjà payés ne changent jamais."
                : $"Tarif de {cellule.NiveauNom} enregistré : {MontantsFcfa.Formater(nouveau)} (« {cellule.TypeNom} », {periode}). Les élèves déjà inscrits dans ce niveau sont facturés si le frais est obligatoire.";
            Reussir(alerte is null ? message : $"{message} {alerte}");
            if (ancien is not null && cellule.GrilleId is { } modifie)
                await ProposerMiseAJourAsync(modifie, cellule.NiveauNom, nouveau);
        }
        catch (Exception ex)
        {
            // La case reste ouverte avec le motif : l'utilisateur corrige ou annule sans perdre sa saisie.
            var texte = Traduire(ex, ancien is null ? EchecEnregistrement : EchecModification);
            cellule.Erreur = texte;
            Echouer(texte);
        }
        finally
        {
            cellule.EstEnCours = false;
        }
    }

    private async Task RetirerAsync(CelluleTarif cellule)
    {
        if (cellule.GrilleId is not { } id)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("retirer un tarif"));
            return;
        }

        EffacerMessages();
        var description = $"{cellule.NiveauNom} pour « {cellule.TypeNom} » ({PeriodeNom})";
        try
        {
            var (factures, nonPayes) = await _grilles.CompterFraisDuTarifAsync(id, CancellationToken.None);
            var effet = factures == 0
                ? "Aucun élève n'a encore ce frais."
                : $"{Eleves(factures)} {(factures > 1 ? "gardent" : "garde")} ce frais : les frais déjà facturés ne sont jamais supprimés.";
            var confirme = await _modal.ConfirmerAsync(
                "Retirer ce tarif ?",
                $"Tarif de {description} : {cellule.MontantTexte}. {effet} Les prochains élèves de ce niveau ne seront plus facturés.",
                ct => _grilles.ArchiverGrilleTarifaireAsync(id, ct),
                texteConfirmer: "Retirer", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"Le tarif de {description} est retiré. {effet}");
                if (nonPayes > 0 && GardeDroits.Autorise(CodesPermission.FraisAnnuler))
                    await ProposerAnnulationAsync(id, cellule.NiveauNom, nonPayes);
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRetrait));
        }
    }

    private static string Eleves(int n) => n > 1 ? $"{n} élèves" : "1 élève";

    /// <summary>Finances, Travail 2 (§3.3) : un nouveau montant vaut pour les nouveaux frais ; on propose d'aligner ceux encore sans paiement.</summary>
    private async Task ProposerMiseAJourAsync(Guid grilleId, string niveau, decimal montant)
    {
        try
        {
            var (_, nonPayes) = await _grilles.CompterFraisDuTarifAsync(grilleId, CancellationToken.None);
            if (nonPayes == 0) return;
            var misAJour = 0;
            var confirme = await _modal.ConfirmerAsync(
                $"Mettre à jour les {nonPayes} frais encore non payés ?",
                $"{Eleves(nonPayes)} de {niveau} {(nonPayes > 1 ? "ont" : "a")} ce frais sans aucun paiement. Ils passeront à {MontantsFcfa.Formater(montant)}. Les frais déjà payés, même en partie, ne changent pas.",
                async ct => misAJour = await _grilles.MettreAJourFraisNonPayesAsync(grilleId, ct),
                texteConfirmer: "Mettre à jour", texteAnnuler: "Garder les montants");
            if (confirme) Reussir($"{misAJour} frais mis à jour à {MontantsFcfa.Formater(montant)}. Les frais déjà payés n'ont pas changé.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, "Les frais non payés n'ont pas pu être mis à jour. Le nouveau tarif est bien enregistré ; réessayez dans un instant."));
        }
    }

    /// <summary>Finances, Travail 2 (§3.3) : retirer un tarif garde les frais ; on propose d'annuler ceux encore sans paiement (droit frais.annuler).</summary>
    private async Task ProposerAnnulationAsync(Guid grilleId, string niveau, int nonPayes)
    {
        try
        {
            var annules = 0;
            var confirme = await _modal.ConfirmerAsync(
                $"Annuler les {nonPayes} frais non payés ?",
                $"{Eleves(nonPayes)} de {niveau} {(nonPayes > 1 ? "ont" : "a")} ce frais sans aucun paiement. Ils seront annulés, avec le motif « Tarif retiré du niveau {niveau} », et resteront visibles dans l'historique. Les frais payés sont gardés.",
                async ct => annules = await _grilles.AnnulerFraisNonPayesAsync(grilleId, $"Tarif retiré du niveau {niveau}", ct),
                texteConfirmer: "Annuler ces frais", texteAnnuler: "Garder les frais", destructif: true);
            if (confirme) Reussir($"{annules} frais non payés annulés. Ils restent visibles, barrés, dans la fiche de chaque élève.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, "Les frais non payés n'ont pas pu être annulés. Le tarif est bien retiré ; réessayez dans un instant."));
        }
    }

    // ---------- Saisie en lot ----------

    private readonly record struct ResultatLot(int Crees, string? Erreur);

    /// <summary>Crée les tarifs dans l'ordre, et S'ARRÊTE au premier échec : le résultat dit combien ont été enregistrés avant l'arrêt. Rien d'enregistré n'est annulé.</summary>
    private async Task<ResultatLot> CreerEnLotAsync(IEnumerable<(Guid Niveau, Guid Type, decimal Montant)> elements)
    {
        var crees = 0;
        foreach (var (niveau, type, montant) in elements)
        {
            try
            {
                await CreerTarifAsync(niveau, type, montant);
                crees++;
            }
            catch (Exception ex)
            {
                return new ResultatLot(crees, Traduire(ex, EchecLot));
            }
        }

        return new ResultatLot(crees, null);
    }

    private async Task AppliquerATousAsync(ColonneTarif colonne)
    {
        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("ajouter un tarif"));
            return;
        }

        var cellules = Lignes.Select(l => l.Cellules.First(c => c.TypeId == colonne.Type.Id)).ToList();
        var manquantes = cellules.Where(c => !c.ADesTarif).ToList();
        if (manquantes.Count == 0)
        {
            Echouer($"Tous les niveaux ont déjà un tarif pour « {colonne.Nom} » ({PeriodeNom}). Modifiez-les un par un si besoin.");
            return;
        }

        EffacerMessages();
        var modal = new AppliquerMontantNiveauxViewModel(colonne.Nom, PeriodeNom, manquantes.Count, cellules.Count - manquantes.Count);
        if (await _modal.OuvrirAsync(modal) is not { } montant)
        {
            return;
        }

        var deja = cellules.Count - manquantes.Count;
        var resultat = await CreerEnLotAsync(manquantes.Select(c => (c.NiveauId, c.TypeId, montant)));
        await ChargerAsync();

        if (resultat.Erreur is null)
        {
            Reussir($"{MontantsFcfa.Formater(montant)} appliqués à {resultat.Crees} {Pluriel(resultat.Crees, "niveau", "niveaux")} pour « {colonne.Nom} » ({PeriodeNom})"
                + (deja > 0 ? $" ; {deja} {Pluriel(deja, "niveau déjà renseigné conservé", "niveaux déjà renseignés conservés")}." : "."));
        }
        else
        {
            Echouer(resultat.Crees > 0
                ? $"{resultat.Crees} {Pluriel(resultat.Crees, "tarif a été enregistré", "tarifs ont été enregistrés")} avant l'arrêt de l'opération. {resultat.Erreur}"
                : resultat.Erreur);
        }
    }

    private async Task CopierDepuisNiveauAsync(LigneNiveauTarifs cible)
    {
        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("ajouter un tarif"));
            return;
        }

        var sources = Lignes.Where(l => l.NiveauId != cible.NiveauId && l.NombreAvecTarif > 0)
            .Select(l => new SourceNiveau(l.NiveauId, l.NiveauNom, l.NombreAvecTarif)).ToList();
        if (sources.Count == 0)
        {
            Echouer($"Aucun autre niveau n'a encore de tarif pour « {PeriodeNom} » : il n'y a rien à copier.");
            return;
        }

        EffacerMessages();
        var modal = new CopierTarifsNiveauViewModel(cible.NiveauNom, PeriodeNom, sources);
        if (await _modal.OuvrirAsync(modal) is not { } sourceId)
        {
            return;
        }

        var source = Lignes.First(l => l.NiveauId == sourceId);
        var aCopier = source.Cellules.Where(c => c.ADesTarif)
            .Select(c => (Cible: cible.Cellules.First(x => x.TypeId == c.TypeId), c.Montant))
            .Where(x => !x.Cible.ADesTarif)
            .ToList();
        if (aCopier.Count == 0)
        {
            Echouer($"{cible.NiveauNom} a déjà un tarif pour chacun des types de {source.NiveauNom}. Rien n'a été copié.");
            return;
        }

        var resultat = await CreerEnLotAsync(aCopier.Select(x => (cible.NiveauId, x.Cible.TypeId, x.Montant!.Value)));
        await ChargerAsync();

        if (resultat.Erreur is null)
        {
            Reussir($"{resultat.Crees} {Pluriel(resultat.Crees, "tarif copié", "tarifs copiés")} de {source.NiveauNom} vers {cible.NiveauNom} pour « {PeriodeNom} ».");
        }
        else
        {
            Echouer(resultat.Crees > 0
                ? $"{resultat.Crees} {Pluriel(resultat.Crees, "tarif a été copié", "tarifs ont été copiés")} avant l'arrêt de l'opération. {resultat.Erreur}"
                : resultat.Erreur);
        }
    }

    // ---------- Anciens tarifs ----------

    private async Task ConvertirAsync(LigneAncienTarif ancien)
    {
        if (!PeutCreer || !PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("convertir un tarif"));
            return;
        }

        var grille = ancien.Grille;
        var cibles = grille.NiveauClasseId is { } niveauId
            ? _niveauxTries.Where(n => n.Id == niveauId).ToList()
            : _niveauxTries.ToList();
        if (cibles.Count == 0)
        {
            Echouer("Créez d'abord vos niveaux de classe (Paramètres > Académique), puis convertissez ce tarif. Vous pouvez aussi le retirer.");
            return;
        }

        bool Existe(Guid niveau) => _toutes.Any(x =>
            x.Id != grille.Id && x.TypeFraisId == grille.TypeFraisId && x.PeriodeFraisId == grille.PeriodeFraisId
            && x.NiveauClasseId == niveau && x.Secteur == _secteur && x.TypeEnseignement == grille.TypeEnseignement);

        var aCreer = cibles.Where(n => !Existe(n.Id)).ToList();
        var deja = cibles.Count - aCreer.Count;
        var montant = MontantsFcfa.Formater(grille.Montant);

        EffacerMessages();
        try
        {
            var message = $"« {ancien.Titre} » : {montant} sera enregistré pour {aCreer.Count} {Pluriel(aCreer.Count, "niveau", "niveaux")}"
                + (deja > 0 ? $" ({deja} {Pluriel(deja, "niveau déjà renseigné ne sera pas modifié", "niveaux déjà renseignés ne seront pas modifiés")})" : string.Empty)
                + ", pour votre établissement. L'ancien tarif sera ensuite retiré.";

            var confirme = await _modal.ConfirmerAsync(
                "Convertir ce tarif ?", message,
                async ct =>
                {
                    foreach (var niveau in aCreer)
                    {
                        await _grilles.CreerGrilleTarifaireAsync(
                            new CreerGrilleTarifaireApiRequest(grille.TypeFraisId, grille.PeriodeFraisId, _secteur, grille.TypeEnseignement, grille.Montant, niveau.Id), ct);
                    }

                    await _grilles.ArchiverGrilleTarifaireAsync(grille.Id, ct);
                },
                texteConfirmer: "Convertir");

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"« {ancien.Titre} » : {montant} appliqué à {aCreer.Count} {Pluriel(aCreer.Count, "niveau", "niveaux")}"
                    + (deja > 0 ? $" ({deja} {Pluriel(deja, "déjà renseigné conservé", "déjà renseignés conservés")})" : string.Empty)
                    + ". L'ancien tarif est retiré.");
            }
        }
        catch (Exception ex)
        {
            await ChargerAsync();
            Echouer(Traduire(ex, EchecConversion));
        }
    }

    private async Task RetirerAncienAsync(LigneAncienTarif ancien)
    {
        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("retirer un tarif"));
            return;
        }

        EffacerMessages();
        try
        {
            var confirme = await _modal.ConfirmerAsync(
                "Retirer ce tarif ?",
                $"« {ancien.Titre} » ({ancien.Detail}) sera retiré. Les frais déjà assignés aux élèves ne changent pas.",
                ct => _grilles.ArchiverGrilleTarifaireAsync(ancien.Grille.Id, ct),
                texteConfirmer: "Retirer", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"Le tarif « {ancien.Titre} » ({MontantsFcfa.Formater(ancien.Grille.Montant)}) est retiré.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRetrait));
        }
    }
}
