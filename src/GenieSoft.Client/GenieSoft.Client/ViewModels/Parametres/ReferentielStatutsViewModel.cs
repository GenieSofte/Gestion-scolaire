using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Regles;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Socle des deux sections de statuts (élèves, enseignants) de Paramètres &gt; Académique : un seul composant d'écran pour les deux
/// (RAPPORT.md §96, Phase 1) au lieu de deux cartes quasi dupliquées. Le code est DÉRIVÉ du libellé et jamais saisi ; le libellé est
/// unique (sans casse ni accents) ; le résultat de l'ajout s'affiche en haut de la section.
/// </summary>
public abstract partial class ReferentielStatutsViewModel : SectionAcademiqueViewModelBase
{
    private readonly HashSet<string> _touches = [];
    private bool _application;

    protected ReferentielStatutsViewModel(string titre, string description, string exemple, bool avecEffectifs, string codePermissionCreer)
    {
        Titre = titre;
        Description = description;
        Exemple = exemple;
        AvecEffectifs = avecEffectifs;
        _codePermissionCreer = codePermissionCreer;
    }

    private readonly string _codePermissionCreer;

    public string Titre { get; }

    public string Description { get; }

    /// <summary>Exemple de libellé donné dans les messages (« Transféré », « Vacataire »).</summary>
    public string Exemple { get; }

    /// <summary>Vrai pour les statuts d'élèves : le choix « dans / hors effectifs » n'existe que pour eux.</summary>
    public bool AvecEffectifs { get; }

    public ObservableCollection<LigneStatut> Statuts { get; } = [];

    // ---------- Droits ----------

    public bool PeutCreer => GardeDroits.Autorise(_codePermissionCreer);

    public bool EstEnLectureSeule => !PeutCreer;

    public bool FormulaireModifiable => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouter => PeutCreer && FormulaireModifiable;

    protected override void SurChargementTermine()
    {
        OnPropertyChanged(nameof(FormulaireModifiable));
        OnPropertyChanged(nameof(PeutAjouter));
        OnPropertyChanged(nameof(AjoutActif));
    }

    // ---------- Création ----------

    [ObservableProperty]
    public partial string NouveauLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauLibelleErreur { get; set; }

    /// <summary>Statuts d'élèves : vrai = les élèves de ce statut comptent dans les effectifs. Faux par défaut : le cas le plus fréquent est
    /// de créer le statut « sortant » qui manque pour qu'Archiver fonctionne (RAPPORT.md §39.19).</summary>
    [ObservableProperty]
    public partial bool CompteDansLesEffectifs { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutActif))]
    public partial bool EstEnCoursAjout { get; set; }

    public bool AjoutActif => PeutAjouter && !EstEnCoursAjout;

    /// <summary>Phrase qui dit la conséquence du choix « dans / hors effectifs ».</summary>
    public string ConsequenceEffectifs => CompteDansLesEffectifs
        ? "Les élèves de ce statut sont comptés dans les effectifs et restent dans les listes d'appel."
        : "Les élèves de ce statut ne sont plus comptés dans les effectifs (élève sorti, transféré…).";

    partial void OnCompteDansLesEffectifsChanged(bool value) => OnPropertyChanged(nameof(ConsequenceEffectifs));

    [RelayCommand]
    private void DefinirHorsEffectifs() => CompteDansLesEffectifs = false;

    [RelayCommand]
    private void DefinirDansEffectifs() => CompteDansLesEffectifs = true;

    partial void OnNouveauLibelleChanged(string value)
    {
        if (_application) return;
        _touches.Add(ReglesStatut.ChampLibelle);
        Valider();
    }

    /// <summary>Lit les statuts existants.</summary>
    protected abstract Task<IReadOnlyList<LigneStatut>> LireAsync(CancellationToken ct);

    /// <summary>Crée le statut. Le code est déjà dérivé du libellé.</summary>
    protected abstract Task CreerAsync(string code, string libelle, bool compteCommeActif, CancellationToken ct);

    protected abstract string MessageEchecChargement { get; }

    protected abstract string MessageEchecCreation { get; }

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var lignes = await LireAsync(CancellationToken.None);
            Statuts.Clear();
            foreach (var ligne in lignes.OrderByDescending(l => l.EstSysteme).ThenBy(l => l.Libelle, StringComparer.CurrentCultureIgnoreCase))
            {
                Statuts.Add(ligne);
            }
        }, MessageEchecChargement);
    }

    private ResultatValidation Valider()
    {
        var resultat = ReglesStatut.Valider(NouveauLibelle, Statuts.Select(s => new StatutExistant(s.Code, s.Libelle, s.EstSysteme)).ToList(), Exemple);
        NouveauLibelleErreur = _touches.Contains(ReglesStatut.ChampLibelle) ? resultat.Erreur(ReglesStatut.ChampLibelle) : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterAsync()
    {
        if (!PeutAjouter)
        {
            return;
        }

        _touches.Add(ReglesStatut.ChampLibelle);
        if (!Valider().EstValide)
        {
            Echouer("Corrigez le champ signalé en rouge avant d'ajouter le statut.");
            return;
        }

        EstEnCoursAjout = true;
        EffacerMessages();
        try
        {
            var libelle = TexteNormalise.Nettoyer(NouveauLibelle);
            var compte = CompteDansLesEffectifs;
            await CreerAsync(TexteNormalise.CodeDepuisLibelle(libelle), libelle, compte, CancellationToken.None);

            _application = true;
            try
            {
                NouveauLibelle = string.Empty;
                NouveauLibelleErreur = null;
                CompteDansLesEffectifs = false;
            }
            finally
            {
                _application = false;
            }

            _touches.Clear();
            await ChargerAsync();
            Reussir(AvecEffectifs
                ? $"Le statut « {libelle} » est ajouté. {(compte ? "Les élèves qui l'auront resteront comptés dans les effectifs." : "Les élèves qui l'auront ne seront plus comptés dans les effectifs.")}"
                : $"Le statut « {libelle} » est ajouté.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, MessageEchecCreation));
        }
        finally
        {
            EstEnCoursAjout = false;
        }
    }
}

/// <summary>Section « Statuts des élèves ».</summary>
public sealed class StatutsElevesViewModel : ReferentielStatutsViewModel
{
    private readonly IStatutEleveRepository _statuts;

    public StatutsElevesViewModel(IStatutEleveRepository statuts)
        : base("Statuts des élèves",
            "Ils servent à « Nouvel élève » et à Archiver / Réactiver dans la liste des élèves. Le code est déduit du libellé : vous n'avez pas à le saisir.",
            "Transféré", avecEffectifs: true, CodesPermission.StatutEleveCreer)
    {
        _statuts = statuts;
        _ = ChargerAsync();
    }

    protected override string MessageEchecChargement => "Les statuts des élèves n'ont pas pu être chargés sur ce poste.";

    protected override string MessageEchecCreation => "Le statut n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";

    protected override async Task<IReadOnlyList<LigneStatut>> LireAsync(CancellationToken ct) =>
        (await _statuts.ObtenirStatutsElevesAsync(ct)).Select(s => new LigneStatut(s.Id, s.Code, s.Libelle, s.Systeme, s.CompteCommeActif)).ToList();

    protected override Task CreerAsync(string code, string libelle, bool compteCommeActif, CancellationToken ct) =>
        _statuts.CreerStatutEleveAsync(new CreerStatutEleveApiRequest(code, libelle, compteCommeActif), ct);
}

/// <summary>Section « Statuts des enseignants ».</summary>
public sealed class StatutsEnseignantsViewModel : ReferentielStatutsViewModel
{
    private readonly IStatutEnseignantRepository _statuts;

    public StatutsEnseignantsViewModel(IStatutEnseignantRepository statuts)
        : base("Statuts des enseignants",
            "Ils servent à « Nouvel enseignant » (par exemple Vacataire, Permanent). Le code est déduit du libellé : vous n'avez pas à le saisir.",
            "Vacataire", avecEffectifs: false, CodesPermission.StatutEnseignantCreer)
    {
        _statuts = statuts;
        _ = ChargerAsync();
    }

    protected override string MessageEchecChargement => "Les statuts des enseignants n'ont pas pu être chargés sur ce poste.";

    protected override string MessageEchecCreation => "Le statut n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";

    protected override async Task<IReadOnlyList<LigneStatut>> LireAsync(CancellationToken ct) =>
        (await _statuts.ObtenirStatutsEnseignantsAsync(ct)).Select(s => new LigneStatut(s.Id, s.Code, s.Libelle, s.Systeme, compteCommeActif: null)).ToList();

    protected override Task CreerAsync(string code, string libelle, bool compteCommeActif, CancellationToken ct) =>
        _statuts.CreerStatutEnseignantAsync(new CreerStatutEnseignantApiRequest(code, libelle), ct);
}
