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
/// Section « Types d'évaluation » de Paramètres &gt; Académique : les types fournis par GénieSchool (verrouillés) et ceux propres à
/// l'établissement. Refonte du 2026-10-15 (RAPPORT.md §96, Phase 1) :
/// <list type="bullet">
/// <item>Un tableau (libellé, code, origine) remplace les puces : les types système portent un repère « Fourni par GénieSchool » au lieu
/// d'être simplement non cliquables sans explication.</item>
/// <item>Le code se PROPOSE à partir du libellé (« Travaux pratiques » → TRAVAUX_PRATIQUES) tant que l'utilisateur n'en a pas saisi un,
/// comme pour les statuts ; il est en majuscules, sans espace, unique y compris face aux types système, et IMMUABLE une fois créé.</item>
/// <item>Archiver un type encore utilisé par des évaluations est refusé, chiffres à l'appui, avant la demande de confirmation.</item>
/// </list>
/// </summary>
public sealed partial class TypesEvaluationViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les types d'évaluation n'ont pas pu être chargés sur ce poste.";
    private const string EchecCreation = "Le type d'évaluation n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecArchivage = "L'archivage du type d'évaluation n'a pas pu aboutir. Rien n'a été modifié.";

    private readonly ITypeEvaluationRepository _types;
    private readonly IServiceDependants _dependants;
    private readonly IServiceModal _modal;

    private readonly HashSet<string> _touches = [];
    private bool _codeSaisiParUtilisateur;
    private bool _application;
    private bool _categorieChoisie;
    private bool _proposition;

    public TypesEvaluationViewModel(ITypeEvaluationRepository types, IServiceDependants? dependants = null, IServiceModal? modal = null)
    {
        _types = types;
        _dependants = dependants ?? new ServiceDependantsLocal();
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutCreer => GardeDroits.Autorise(CodesPermission.TypeEvaluationCreer);
    public bool PeutModifier => GardeDroits.Autorise(CodesPermission.TypeEvaluationModifier);
    public bool PeutArchiver => GardeDroits.Autorise(CodesPermission.TypeEvaluationArchiver);

    public bool EstEnLectureSeule => !PeutCreer && !PeutModifier && !PeutArchiver;

    public bool FormulaireModifiable => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouter => PeutCreer && FormulaireModifiable;

    protected override void SurChargementTermine()
    {
        OnPropertyChanged(nameof(FormulaireModifiable));
        OnPropertyChanged(nameof(PeutAjouter));
        OnPropertyChanged(nameof(AjoutActif));
    }

    // ---------- Liste ----------

    public ObservableCollection<LigneTypeEvaluation> Types { get; } = [];

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var types = await _types.ObtenirTypesEvaluationAsync(CancellationToken.None);
            Types.Clear();
            foreach (var type in types.OrderByDescending(t => t.Systeme).ThenBy(t => t.Libelle, StringComparer.CurrentCultureIgnoreCase))
            {
                Types.Add(new LigneTypeEvaluation(type));
            }
        }, EchecChargement);
    }

    // ---------- Création ----------

    [ObservableProperty]
    public partial string NouveauLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NouveauCode { get; set; } = string.Empty;

    /// <summary>Indice de la catégorie dans <see cref="LibellesBulletin.Categories"/>. Proposée d'après le code (« COMP… » → Composition)
    /// tant que l'utilisateur n'a pas choisi la sienne.</summary>
    [ObservableProperty]
    public partial int NouvelleCategorieIndex { get; set; }

    public System.Collections.Generic.IReadOnlyList<string> LibellesCategories => LibellesBulletin.LibellesCategories;

    [ObservableProperty]
    public partial string? NouveauLibelleErreur { get; set; }

    [ObservableProperty]
    public partial string? NouveauCodeErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutActif))]
    public partial bool EstEnCoursAjout { get; set; }

    public bool AjoutActif => PeutAjouter && !EstEnCoursAjout;

    partial void OnNouveauLibelleChanged(string value)
    {
        if (_application) return;

        _touches.Add(ReglesTypeEvaluation.ChampLibelle);

        // Le code se propose tout seul d'après le libellé, tant que l'utilisateur n'a pas tapé le sien.
        if (!_codeSaisiParUtilisateur)
        {
            _application = true;
            try
            {
                NouveauCode = ReglesTypeEvaluation.SuggererCode(value);
            }
            finally
            {
                _application = false;
            }

            if (NouveauCode.Length > 0) _touches.Add(ReglesTypeEvaluation.ChampCode);
        }

        Valider();
    }

    partial void OnNouveauCodeChanged(string value)
    {
        if (_application) return;

        _codeSaisiParUtilisateur = value.Length > 0;
        _touches.Add(ReglesTypeEvaluation.ChampCode);
        ProposerCategorie(value);
        Valider();
    }

    /// <summary>Tant que l'utilisateur n'a pas touché au menu, la catégorie suit le code (« COMP » → Composition).</summary>
    private void ProposerCategorie(string code)
    {
        if (_categorieChoisie)
        {
            return;
        }

        var suggeree = ReglesTypeEvaluation.SuggererCategorie(code);
        _proposition = true;
        try
        {
            NouvelleCategorieIndex = LibellesBulletin.IndiceCategorie(suggeree == GenieSoft.Domain.Enums.CategorieEvaluation.Autre
                ? GenieSoft.Domain.Enums.CategorieEvaluation.Devoir
                : suggeree);
        }
        finally
        {
            _proposition = false;
        }
    }

    partial void OnNouvelleCategorieIndexChanged(int value)
    {
        if (!_proposition)
        {
            _categorieChoisie = true;
        }
    }

    private ResultatValidation Valider()
    {
        var resultat = ReglesTypeEvaluation.Valider(NouveauCode, NouveauLibelle,
            Types.Select(t => new TypeEvaluationExistant(t.Type.Id, t.Code, t.Libelle, t.EstSysteme)).ToList());
        NouveauLibelleErreur = _touches.Contains(ReglesTypeEvaluation.ChampLibelle) ? resultat.Erreur(ReglesTypeEvaluation.ChampLibelle) : null;
        NouveauCodeErreur = _touches.Contains(ReglesTypeEvaluation.ChampCode) ? resultat.Erreur(ReglesTypeEvaluation.ChampCode) : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterAsync()
    {
        if (!PeutAjouter)
        {
            return;
        }

        _touches.UnionWith([ReglesTypeEvaluation.ChampCode, ReglesTypeEvaluation.ChampLibelle]);
        if (!Valider().EstValide)
        {
            Echouer("Corrigez les champs signalés en rouge avant d'ajouter le type d'évaluation.");
            return;
        }

        EstEnCoursAjout = true;
        EffacerMessages();
        try
        {
            var libelle = TexteNormalise.Nettoyer(NouveauLibelle);
            var code = ReglesTypeEvaluation.NormaliserCode(NouveauCode);
            await _types.CreerTypeEvaluationAsync(new CreerTypeEvaluationApiRequest(code, libelle, LibellesBulletin.CategorieA(NouvelleCategorieIndex)), CancellationToken.None);

            _application = true;
            try
            {
                NouveauLibelle = string.Empty;
                NouveauCode = string.Empty;
                NouveauLibelleErreur = NouveauCodeErreur = null;
            }
            finally
            {
                _application = false;
            }

            _touches.Clear();
            _codeSaisiParUtilisateur = false;
            _categorieChoisie = false;
            ProposerCategorie(string.Empty);
            await ChargerAsync();
            Reussir($"Le type d'évaluation « {libelle} » est ajouté. Il apparaît dans la saisie des notes.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecCreation));
        }
        finally
        {
            EstEnCoursAjout = false;
        }
    }

    // ---------- Modifier / archiver ----------

    [RelayCommand]
    private async Task ModifierAsync(LigneTypeEvaluation? ligne)
    {
        if (ligne is null || ligne.EstSysteme)
        {
            return;
        }

        if (!PeutModifier)
        {
            Echouer(GardeDroits.MessageRefus("modifier un type d'évaluation"));
            return;
        }

        EffacerMessages();
        var enregistre = await _modal.OuvrirAsync(new ModifierTypeEvaluationViewModel(ligne.Type, _types));
        if (enregistre == true)
        {
            await ChargerAsync();
            Reussir($"Le type d'évaluation « {ligne.Libelle} » est modifié.");
        }
    }

    [RelayCommand]
    private async Task ArchiverAsync(LigneTypeEvaluation? ligne)
    {
        if (ligne is null || ligne.EstSysteme)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("archiver un type d'évaluation"));
            return;
        }

        EffacerMessages();
        try
        {
            var dependants = await _dependants.PourTypeEvaluationAsync(ligne.Type.Id, CancellationToken.None);
            if (dependants.EstBloquant)
            {
                Echouer(dependants.MessageTypeEvaluation(ligne.Libelle));
                return;
            }

            var confirme = await _modal.ConfirmerAsync(
                "Archiver ce type d'évaluation ?",
                $"Le type « {ligne.Libelle} » sera archivé et ne sera plus proposé dans la saisie des notes.",
                ct => _types.ArchiverTypeEvaluationAsync(ligne.Type.Id, ct),
                texteConfirmer: "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"Le type d'évaluation « {ligne.Libelle} » est archivé.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecArchivage));
        }
    }
}
