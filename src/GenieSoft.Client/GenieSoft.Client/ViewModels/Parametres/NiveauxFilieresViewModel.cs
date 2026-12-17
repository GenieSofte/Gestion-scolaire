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
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Section « Niveaux &amp; filières » de Paramètres &gt; Académique : les niveaux scolaires groupés par cycle et, quand le type d'enseignement
/// « Professionnel » est activé, les filières. Refonte du 2026-10-15 (RAPPORT.md §96, Phase 1) :
/// <list type="bullet">
/// <item>UNE liste groupée par cycle remplace les cinq blocs copiés-collés ; chaque niveau est une ligne avec son examen et un menu
/// d'actions visible (les anciens badges n'indiquaient pas qu'ils étaient cliquables).</item>
/// <item>Seuls les cycles ACTIVÉS dans l'onglet Identité acceptent de nouveaux niveaux (un « Lycée » dans une école primaire n'a pas de sens).</item>
/// <item>L'examen national associé se choisit dès la création, plus seulement dans la modale de modification.</item>
/// <item>Nom unique dans son cycle (sans casse ni accents), vérifié dès la saisie et par le service ; archivage refusé tant qu'une classe,
/// un coefficient ou une grille tarifaire utilise le niveau.</item>
/// <item>Les filières (et leurs types) vivent ici, avec les mêmes règles d'unicité et de dépendants.</item>
/// </list>
/// </summary>
public sealed partial class NiveauxFilieresViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les niveaux scolaires n'ont pas pu être chargés sur ce poste.";
    private const string EchecNiveau = "Le niveau n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecArchivageNiveau = "L'archivage du niveau n'a pas pu aboutir. Rien n'a été modifié.";
    private const string EchecFiliere = "La filière n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecTypeFiliere = "Le type de filière n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecArchivageFiliere = "L'archivage de la filière n'a pas pu aboutir. Rien n'a été modifié.";

    private readonly INiveauClasseRepository _niveaux;
    private readonly IEtablissementCycleActifRepository _cyclesActifs;
    private readonly ITypeFiliereRepository _typesFilieres;
    private readonly IFiliereRepository _filieres;
    private readonly ParametresStructureViewModel _structure;
    private readonly IServiceDependants _dependants;
    private readonly IServiceModal _modal;

    private readonly HashSet<string> _touchesNiveau = [];
    private readonly HashSet<string> _touchesFiliere = [];
    private readonly HashSet<string> _touchesTypeFiliere = [];
    private bool _application;

    public NiveauxFilieresViewModel(
        INiveauClasseRepository niveaux, IEtablissementCycleActifRepository cyclesActifs,
        ITypeFiliereRepository typesFilieres, IFiliereRepository filieres, ParametresStructureViewModel structure,
        IServiceDependants? dependants = null, IServiceModal? modal = null)
    {
        _niveaux = niveaux;
        _cyclesActifs = cyclesActifs;
        _typesFilieres = typesFilieres;
        _filieres = filieres;
        _structure = structure;
        _dependants = dependants ?? new ServiceDependantsLocal();
        _modal = modal ?? ServiceModal.Instance;

        Cycles =
        [
            new GroupeCycle(CycleApi.Prescolaire, "Jardin d'enfants"),
            new GroupeCycle(CycleApi.Primaire, "Primaire"),
            new GroupeCycle(CycleApi.College, "Collège"),
            new GroupeCycle(CycleApi.Lycee, "Lycée"),
        ];

        // « Filières » n'est visible que si le type d'enseignement Professionnel est activé (carte « Décisions définitives »).
        _structure.PropertyChanged += SurChangementStructure;

        _ = ChargerAsync();
    }

    private void SurChangementStructure(object? expediteur, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ParametresStructureViewModel.TypeProfessionnelActif))
        {
            OnPropertyChanged(nameof(FilieresVisibles));
        }
    }

    // ---------- Droits ----------

    public bool PeutCreerNiveau => GardeDroits.Autorise(CodesPermission.NiveauClasseCreer);
    public bool PeutModifierNiveau => GardeDroits.Autorise(CodesPermission.NiveauClasseModifier);
    public bool PeutArchiverNiveau => GardeDroits.Autorise(CodesPermission.NiveauClasseArchiver);
    public bool PeutCreerFiliere => GardeDroits.Autorise(CodesPermission.FiliereCreer);
    public bool PeutModifierFiliere => GardeDroits.Autorise(CodesPermission.FiliereModifier);
    public bool PeutArchiverFiliere => GardeDroits.Autorise(CodesPermission.FiliereArchiver);
    public bool PeutCreerTypeFiliere => GardeDroits.Autorise(CodesPermission.TypeFiliereCreer);

    public bool EstEnLectureSeule => !PeutCreerNiveau && !PeutModifierNiveau && !PeutArchiverNiveau
        && !PeutCreerFiliere && !PeutModifierFiliere && !PeutArchiverFiliere && !PeutCreerTypeFiliere;

    public bool FormulairesModifiables => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouterNiveau => PeutCreerNiveau && FormulairesModifiables && !AucunCycleActif;

    public bool PeutAjouterFiliere => PeutCreerFiliere && FormulairesModifiables;

    public bool PeutAjouterTypeFiliere => PeutCreerTypeFiliere && FormulairesModifiables;

    protected override void SurChargementTermine()
    {
        OnPropertyChanged(nameof(FormulairesModifiables));
        OnPropertyChanged(nameof(PeutAjouterNiveau));
        OnPropertyChanged(nameof(AjoutNiveauActif));
        OnPropertyChanged(nameof(PeutAjouterFiliere));
        OnPropertyChanged(nameof(PeutAjouterTypeFiliere));
        // Les boutons lisent ces propriétés dérivées : sans ces avis, ils restent grisés après le chargement.
        OnPropertyChanged(nameof(AjoutFiliereActif));
        OnPropertyChanged(nameof(AjoutTypeFiliereActif));
        OnPropertyChanged(nameof(AucunCycleActif));
        OnPropertyChanged(nameof(AucuneFiliere));
    }

    // ---------- Niveaux ----------

    public ObservableCollection<GroupeCycle> Cycles { get; }

    /// <summary>Cycles proposés dans le formulaire « Nouveau niveau » : uniquement ceux qui sont activés.</summary>
    public ObservableCollection<OptionCycle> CyclesDisponibles { get; } = [];

    public IReadOnlyList<OptionTypeExamen> ExamensDisponibles => OptionsTypeExamen.Toutes;

    public bool AucunCycleActif => !EstEnCoursChargement && !ChargementEchoue && CyclesDisponibles.Count == 0;

    [ObservableProperty]
    public partial OptionCycle? NouveauNiveauCycle { get; set; }

    [ObservableProperty]
    public partial string NouveauNiveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OptionTypeExamen NouveauNiveauExamen { get; set; } = OptionsTypeExamen.Toutes[0];

    [ObservableProperty]
    public partial string? NouveauNiveauNomErreur { get; set; }

    [ObservableProperty]
    public partial string? NouveauNiveauCycleErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutNiveauActif))]
    public partial bool EstEnCoursAjoutNiveau { get; set; }

    public bool AjoutNiveauActif => PeutAjouterNiveau && !EstEnCoursAjoutNiveau;

    partial void OnNouveauNiveauNomChanged(string value)
    {
        if (_application) return;
        _touchesNiveau.Add(ReglesNiveauClasse.ChampNom);
        ValiderNiveauSaisi();
    }

    partial void OnNouveauNiveauCycleChanged(OptionCycle? value)
    {
        if (_application) return;
        _touchesNiveau.Add("Cycle");
        ValiderNiveauSaisi();
    }

    private ResultatValidation EvaluerNiveau(out string? erreurCycle)
    {
        erreurCycle = NouveauNiveauCycle is null ? "Choisissez le cycle de ce niveau." : null;
        var cycle = NouveauNiveauCycle is { } c ? (Cycle)c.Cycle : Cycle.Primaire;
        return ReglesNiveauClasse.Valider(NouveauNiveauNom, cycle,
            Cycles.SelectMany(g => g.Niveaux).Select(n => new NiveauExistant(n.Id, n.Nom, (Cycle)n.Niveau.Cycle)).ToList());
    }

    private ResultatValidation ValiderNiveauSaisi()
    {
        var resultat = EvaluerNiveau(out var erreurCycle);
        NouveauNiveauNomErreur = _touchesNiveau.Contains(ReglesNiveauClasse.ChampNom) ? resultat.Erreur(ReglesNiveauClasse.ChampNom) : null;
        NouveauNiveauCycleErreur = _touchesNiveau.Contains("Cycle") ? erreurCycle : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterNiveauAsync()
    {
        if (!PeutAjouterNiveau)
        {
            return;
        }

        _touchesNiveau.UnionWith([ReglesNiveauClasse.ChampNom, "Cycle"]);
        var resultat = ValiderNiveauSaisi();
        if (!resultat.EstValide || NouveauNiveauCycle is null)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'ajouter le niveau.");
            return;
        }

        EstEnCoursAjoutNiveau = true;
        EffacerMessages();
        try
        {
            var nom = TexteNormalise.Nettoyer(NouveauNiveauNom);
            var cycle = NouveauNiveauCycle;
            await _niveaux.CreerNiveauClasseAsync(new CreerNiveauClasseApiRequest(nom, cycle.Cycle, NouveauNiveauExamen.Valeur), CancellationToken.None);

            _application = true;
            try
            {
                NouveauNiveauNom = string.Empty;
                NouveauNiveauExamen = OptionsTypeExamen.Toutes[0];
                NouveauNiveauNomErreur = NouveauNiveauCycleErreur = null;
            }
            finally
            {
                _application = false;
            }

            _touchesNiveau.Clear();
            await ChargerAsync();
            Reussir($"Le niveau {nom} ({cycle.Libelle}) est créé.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecNiveau));
        }
        finally
        {
            EstEnCoursAjoutNiveau = false;
        }
    }

    [RelayCommand]
    private async Task ModifierNiveauAsync(LigneNiveau? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutModifierNiveau)
        {
            Echouer(GardeDroits.MessageRefus("modifier un niveau scolaire"));
            return;
        }

        EffacerMessages();
        var enregistre = await _modal.OuvrirAsync(new ModifierNiveauClasseViewModel(ligne.Niveau, _niveaux));
        if (enregistre == true)
        {
            await ChargerAsync();
            Reussir($"Le niveau {ligne.Nom} est modifié.");
        }
    }

    [RelayCommand]
    private async Task ArchiverNiveauAsync(LigneNiveau? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutArchiverNiveau)
        {
            Echouer(GardeDroits.MessageRefus("archiver un niveau scolaire"));
            return;
        }

        EffacerMessages();
        try
        {
            var dependants = await _dependants.PourNiveauAsync(ligne.Id, CancellationToken.None);
            if (dependants.EstBloquant)
            {
                Echouer(dependants.MessageNiveau(ligne.Nom));
                return;
            }

            var confirme = await _modal.ConfirmerAsync(
                "Archiver ce niveau ?",
                $"Le niveau {ligne.Nom} sera archivé et ne sera plus proposé pour de nouvelles classes.",
                ct => _niveaux.ArchiverNiveauClasseAsync(ligne.Id, ct),
                texteConfirmer: "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"Le niveau {ligne.Nom} est archivé.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecArchivageNiveau));
        }
    }

    // ---------- Filières ----------

    /// <summary>Vrai si le type d'enseignement « Professionnel » est activé : sans lui, les filières n'ont pas lieu d'être.</summary>
    public bool FilieresVisibles => _structure.TypeProfessionnelActif;

    public ObservableCollection<TypeFiliereApiDto> TypesFilieres { get; } = [];

    public ObservableCollection<LigneFiliere> Filieres { get; } = [];

    public bool AucuneFiliere => Filieres.Count == 0 && !EstEnCoursChargement && !ChargementEchoue;

    [ObservableProperty]
    public partial TypeFiliereApiDto? TypeFiliereSelectionne { get; set; }

    [ObservableProperty]
    public partial string NouvelleFiliereNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouvelleFiliereTypeErreur { get; set; }

    [ObservableProperty]
    public partial string? NouvelleFiliereNomErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutFiliereActif))]
    public partial bool EstEnCoursAjoutFiliere { get; set; }

    public bool AjoutFiliereActif => PeutAjouterFiliere && !EstEnCoursAjoutFiliere;

    /// <summary>Le formulaire « Nouveau type de filière » est replié par défaut : c'est un cas secondaire (on crée rarement un type).</summary>
    [ObservableProperty]
    public partial bool AfficherFormulaireTypeFiliere { get; set; }

    [RelayCommand]
    private void BasculerFormulaireTypeFiliere() => AfficherFormulaireTypeFiliere = !AfficherFormulaireTypeFiliere;

    [ObservableProperty]
    public partial string NouveauTypeFiliereCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NouveauTypeFiliereNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauTypeFiliereCodeErreur { get; set; }

    [ObservableProperty]
    public partial string? NouveauTypeFiliereNomErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutTypeFiliereActif))]
    public partial bool EstEnCoursAjoutTypeFiliere { get; set; }

    public bool AjoutTypeFiliereActif => PeutAjouterTypeFiliere && !EstEnCoursAjoutTypeFiliere;

    partial void OnNouvelleFiliereNomChanged(string value)
    {
        if (_application) return;
        _touchesFiliere.Add(ReglesFiliere.ChampNom);
        ValiderFiliereSaisie();
    }

    partial void OnTypeFiliereSelectionneChanged(TypeFiliereApiDto? value)
    {
        if (_application) return;
        _touchesFiliere.Add(ReglesFiliere.ChampType);
        ValiderFiliereSaisie();
    }

    partial void OnNouveauTypeFiliereCodeChanged(string value)
    {
        if (_application) return;
        _touchesTypeFiliere.Add(ReglesFiliere.ChampCode);
        ValiderTypeFiliereSaisie();
    }

    partial void OnNouveauTypeFiliereNomChanged(string value)
    {
        if (_application) return;
        _touchesTypeFiliere.Add(ReglesFiliere.ChampNom);
        ValiderTypeFiliereSaisie();
    }

    private ResultatValidation ValiderFiliereSaisie()
    {
        var resultat = ReglesFiliere.ValiderFiliere(NouvelleFiliereNom, TypeFiliereSelectionne?.Id,
            Filieres.Select(f => new FiliereExistante(f.Id, f.Nom, f.Filiere.TypeFiliereId)).ToList());
        NouvelleFiliereTypeErreur = _touchesFiliere.Contains(ReglesFiliere.ChampType) ? resultat.Erreur(ReglesFiliere.ChampType) : null;
        NouvelleFiliereNomErreur = _touchesFiliere.Contains(ReglesFiliere.ChampNom) ? resultat.Erreur(ReglesFiliere.ChampNom) : null;
        return resultat;
    }

    private ResultatValidation ValiderTypeFiliereSaisie()
    {
        var resultat = ReglesFiliere.ValiderTypeFiliere(NouveauTypeFiliereCode, NouveauTypeFiliereNom,
            TypesFilieres.Select(t => new TypeFiliereExistant(t.Code, t.Nom, t.Systeme)).ToList());
        NouveauTypeFiliereCodeErreur = _touchesTypeFiliere.Contains(ReglesFiliere.ChampCode) ? resultat.Erreur(ReglesFiliere.ChampCode) : null;
        NouveauTypeFiliereNomErreur = _touchesTypeFiliere.Contains(ReglesFiliere.ChampNom) ? resultat.Erreur(ReglesFiliere.ChampNom) : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterFiliereAsync()
    {
        if (!PeutAjouterFiliere)
        {
            return;
        }

        _touchesFiliere.UnionWith([ReglesFiliere.ChampNom, ReglesFiliere.ChampType]);
        if (!ValiderFiliereSaisie().EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'ajouter la filière.");
            return;
        }

        EstEnCoursAjoutFiliere = true;
        EffacerMessages();
        try
        {
            var nom = TexteNormalise.Nettoyer(NouvelleFiliereNom);
            await _filieres.CreerFiliereAsync(new CreerFiliereApiRequest(nom, TypeFiliereSelectionne!.Id), CancellationToken.None);

            _application = true;
            try
            {
                NouvelleFiliereNom = string.Empty;
                NouvelleFiliereNomErreur = NouvelleFiliereTypeErreur = null;
            }
            finally
            {
                _application = false;
            }

            _touchesFiliere.Clear();
            await ChargerAsync();
            Reussir($"La filière {nom} est créée.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecFiliere));
        }
        finally
        {
            EstEnCoursAjoutFiliere = false;
        }
    }

    [RelayCommand]
    private async Task AjouterTypeFiliereAsync()
    {
        if (!PeutAjouterTypeFiliere)
        {
            return;
        }

        _touchesTypeFiliere.UnionWith([ReglesFiliere.ChampCode, ReglesFiliere.ChampNom]);
        if (!ValiderTypeFiliereSaisie().EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'ajouter le type de filière.");
            return;
        }

        EstEnCoursAjoutTypeFiliere = true;
        EffacerMessages();
        try
        {
            var code = TexteNormalise.Nettoyer(NouveauTypeFiliereCode).ToUpperInvariant();
            var nom = TexteNormalise.Nettoyer(NouveauTypeFiliereNom);
            var id = await _typesFilieres.CreerTypeFiliereAsync(new CreerTypeFiliereApiRequest(code, nom), CancellationToken.None);

            _application = true;
            try
            {
                NouveauTypeFiliereCode = string.Empty;
                NouveauTypeFiliereNom = string.Empty;
                NouveauTypeFiliereCodeErreur = NouveauTypeFiliereNomErreur = null;
            }
            finally
            {
                _application = false;
            }

            _touchesTypeFiliere.Clear();
            await ChargerAsync();
            TypeFiliereSelectionne = TypesFilieres.FirstOrDefault(t => t.Id == id) ?? TypeFiliereSelectionne;
            AfficherFormulaireTypeFiliere = false;
            Reussir($"Le type de filière {nom} est créé. Vous pouvez maintenant y ajouter des filières.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecTypeFiliere));
        }
        finally
        {
            EstEnCoursAjoutTypeFiliere = false;
        }
    }

    [RelayCommand]
    private async Task ModifierFiliereAsync(LigneFiliere? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutModifierFiliere)
        {
            Echouer(GardeDroits.MessageRefus("modifier une filière"));
            return;
        }

        EffacerMessages();
        var enregistre = await _modal.OuvrirAsync(new ModifierFiliereViewModel(ligne.Filiere, _filieres));
        if (enregistre == true)
        {
            await ChargerAsync();
            Reussir($"La filière {ligne.Nom} est modifiée.");
        }
    }

    [RelayCommand]
    private async Task ArchiverFiliereAsync(LigneFiliere? ligne)
    {
        if (ligne is null)
        {
            return;
        }

        if (!PeutArchiverFiliere)
        {
            Echouer(GardeDroits.MessageRefus("archiver une filière"));
            return;
        }

        EffacerMessages();
        try
        {
            var dependants = await _dependants.PourFiliereAsync(ligne.Id, CancellationToken.None);
            if (dependants.EstBloquant)
            {
                Echouer(dependants.MessageFiliere(ligne.Nom));
                return;
            }

            var confirme = await _modal.ConfirmerAsync(
                "Archiver cette filière ?",
                $"La filière {ligne.Nom} sera archivée et ne sera plus proposée pour de nouvelles classes.",
                ct => _filieres.ArchiverFiliereAsync(ligne.Id, ct),
                texteConfirmer: "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"La filière {ligne.Nom} est archivée.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecArchivageFiliere));
        }
    }

    // ---------- Chargement ----------

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var niveaux = await _niveaux.ObtenirNiveauxClassesAsync(CancellationToken.None);
            var actifs = (await _cyclesActifs.ObtenirCyclesActifsAsync(CancellationToken.None)).Select(c => c.Cycle).ToHashSet();
            var types = await _typesFilieres.ObtenirTypesFilieresAsync(CancellationToken.None);
            var filieres = await _filieres.ObtenirFilieresAsync(CancellationToken.None);

            var cycleChoisi = NouveauNiveauCycle?.Cycle;
            var typeChoisi = TypeFiliereSelectionne?.Id;

            _application = true;
            try
            {
                foreach (var groupe in Cycles)
                {
                    groupe.EstActif = actifs.Contains(groupe.Cycle);
                    groupe.Niveaux.Clear();
                    // Ordre de CRÉATION conservé : sans notion d'ordre pédagogique dans le domaine (RAPPORT.md §96, Phase 2), trier par nom
                    // donnerait CE1, CE2, CI, CM1… au lieu de CI, CP, CE1…
                    foreach (var niveau in niveaux.Where(n => n.Cycle == groupe.Cycle))
                    {
                        groupe.Niveaux.Add(new LigneNiveau(niveau));
                    }
                }

                CyclesDisponibles.Clear();
                foreach (var groupe in Cycles.Where(g => g.EstActif))
                {
                    CyclesDisponibles.Add(new OptionCycle(groupe.Cycle, groupe.Libelle));
                }

                NouveauNiveauCycle = CyclesDisponibles.FirstOrDefault(c => c.Cycle == cycleChoisi) ?? CyclesDisponibles.FirstOrDefault();

                TypesFilieres.Clear();
                foreach (var type in types)
                {
                    TypesFilieres.Add(type);
                }

                TypeFiliereSelectionne = TypesFilieres.FirstOrDefault(t => t.Id == typeChoisi) ?? TypesFilieres.FirstOrDefault();

                var nomsTypes = types.ToDictionary(t => t.Id, t => t.Nom);
                Filieres.Clear();
                foreach (var filiere in filieres.OrderBy(f => f.Nom, StringComparer.CurrentCultureIgnoreCase))
                {
                    Filieres.Add(new LigneFiliere(filiere, nomsTypes.GetValueOrDefault(filiere.TypeFiliereId, "—")));
                }
            }
            finally
            {
                _application = false;
            }
        }, EchecChargement);
    }
}
