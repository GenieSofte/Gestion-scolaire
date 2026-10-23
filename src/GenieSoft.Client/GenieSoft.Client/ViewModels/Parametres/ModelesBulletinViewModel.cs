using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Section « Bulletins » de Paramètres &gt; Académique (RAPPORT.md §119, lot 2 du §114) : les modèles de bulletin de l'école et le modèle
/// de chaque niveau.
/// <list type="bullet">
/// <item>Les modèles fournis par GénieSchool (« Collège / lycée », « Formation professionnelle ») ne se modifient pas : on les
/// <b>duplique</b>, puis on modifie la copie (titre, lignes d'en-tête, cases de conduite et de travail, rangs, colonnes).</item>
/// <item>Un modèle déjà utilisé par des bulletins n'est pas modifié sur place : une nouvelle version le remplace, les anciens bulletins
/// gardent celle qui les a produits.</item>
/// <item>Chaque niveau a son modèle ; sans choix, il prend le modèle par défaut de l'école.</item>
/// </list>
/// </summary>
public sealed partial class ModelesBulletinViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les modèles de bulletin n'ont pas pu être chargés sur ce poste.";
    private const string EchecAction = "L'opération sur le modèle de bulletin n'a pas pu aboutir. Rien n'a été modifié.";
    private const string LibelleModeleParDefaut = "Modèle par défaut de l'école";

    private readonly IGabaritBulletinRepository _gabarits;
    private readonly INiveauClasseRepository _niveaux;
    private readonly IModelesBulletinRepository _gestion;
    private readonly IServiceModal _modal;
    private bool _chargement;

    public ModelesBulletinViewModel(
        IGabaritBulletinRepository gabarits, INiveauClasseRepository niveaux, IModelesBulletinRepository gestion, IServiceModal? modal = null)
    {
        _gabarits = gabarits;
        _niveaux = niveaux;
        _gestion = gestion;
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutGerer => GardeDroits.Autorise(CodesPermission.GabaritBulletinCreer);

    public bool EstEnLectureSeule => !PeutGerer;

    public bool ActionsPossibles => PeutGerer && !EstEnCoursChargement && !ChargementEchoue;

    protected override void SurChargementTermine() => OnPropertyChanged(nameof(ActionsPossibles));

    // ---------- Listes ----------

    public ObservableCollection<LigneModeleBulletin> Modeles { get; } = [];

    public ObservableCollection<LigneNiveauModele> Niveaux { get; } = [];

    public bool AucunNiveau => Niveaux.Count == 0;

    public override async Task ChargerAsync()
    {
        await ChargerAvecVerrouAsync(async () =>
        {
            var gabaritsTask = _gabarits.ObtenirGabaritsBulletinAsync(CancellationToken.None);
            var niveauxTask = _niveaux.ObtenirNiveauxClassesAsync(CancellationToken.None);
            await Task.WhenAll(gabaritsTask, niveauxTask);

            // Une ligne par modèle : sa dernière version non archivée.
            var enService = gabaritsTask.Result
                .Where(g => !g.Archive)
                .GroupBy(g => g.Famille)
                .Select(famille => famille.OrderByDescending(g => g.Version).First())
                .OrderByDescending(g => g.Systeme)
                .ThenBy(g => g.Nom, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            var parDefaut = enService.FirstOrDefault(g => g.ParDefaut && !g.Systeme) ?? enService.FirstOrDefault(g => g.ParDefaut);

            _chargement = true;
            try
            {
                Modeles.Clear();
                foreach (var modele in enService)
                {
                    Modeles.Add(new LigneModeleBulletin(modele, parDefaut is not null && modele.Id == parDefaut.Id));
                }

                Niveaux.Clear();
                foreach (var niveau in niveauxTask.Result.OrderBy(n => n.Nom, StringComparer.CurrentCultureIgnoreCase))
                {
                    var choix = new ObservableCollection<ChoixModeleNiveau>(
                        [new ChoixModeleNiveau(null, LibelleModeleParDefaut), .. enService.Where(g => g.DefinitionTypee is not null).Select(g => new ChoixModeleNiveau(g.Famille, g.Nom))]);
                    var selection = choix.FirstOrDefault(c => c.Famille == niveau.ModeleBulletinId) ?? choix[0];
                    var ligne = new LigneNiveauModele(niveau, choix, selection);
                    ligne.PropertyChanged += async (_, e) =>
                    {
                        if (e.PropertyName == nameof(LigneNiveauModele.Selection) && !_chargement)
                        {
                            await AffecterAsync(ligne);
                        }
                    };
                    Niveaux.Add(ligne);
                }
            }
            finally
            {
                _chargement = false;
            }

            OnPropertyChanged(nameof(AucunNiveau));
        }, EchecChargement);
    }

    // ---------- Affectation à un niveau ----------

    private async Task AffecterAsync(LigneNiveauModele ligne)
    {
        EffacerMessages();
        try
        {
            await _gestion.AffecterAuNiveauAsync(ligne.Niveau.Id, ligne.Selection.Famille, CancellationToken.None);
            Reussir(ligne.Selection.Famille is null
                ? $"Le niveau « {ligne.Nom} » utilise désormais le modèle par défaut de l'école."
                : $"Le niveau « {ligne.Nom} » utilise désormais le modèle « {ligne.Selection.Libelle} ».");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecAction));
            await ChargerAsync();
        }
    }

    // ---------- Gestion des modèles ----------

    [RelayCommand]
    private async Task DupliquerAsync(LigneModeleBulletin? ligne)
    {
        if (ligne is null || !ligne.EstUtilisable)
        {
            return;
        }

        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("dupliquer un modèle de bulletin"));
            return;
        }

        EffacerMessages();
        var nom = await _modal.OuvrirAsync(new NomModeleBulletinViewModel(
            "Dupliquer le modèle", $"Copie de {ligne.Nom}", "Dupliquer", Modeles.Select(m => m.Nom).ToList()));
        if (nom is null)
        {
            return;
        }

        try
        {
            await _gestion.DupliquerAsync(ligne.Id, nom, CancellationToken.None);
            await ChargerAsync();
            Reussir($"Le modèle « {nom} » est créé. Modifiez-le pour y inscrire l'en-tête de votre école, puis affectez-le à vos niveaux.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecAction));
        }
    }

    [RelayCommand]
    private async Task ModifierAsync(LigneModeleBulletin? ligne)
    {
        if (ligne is null || ligne.EstSysteme || !ligne.EstUtilisable)
        {
            return;
        }

        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("modifier un modèle de bulletin"));
            return;
        }

        EffacerMessages();
        var autresNoms = Modeles.Where(m => m.Id != ligne.Id).Select(m => m.Nom).ToList();
        var enregistre = await _modal.OuvrirAsync(new ModifierModeleBulletinViewModel(ligne.Modele, _gestion, autresNoms));
        if (enregistre == true)
        {
            await ChargerAsync();
            Reussir($"Le modèle « {ligne.Nom} » est modifié.");
        }
    }

    [RelayCommand]
    private async Task DefinirParDefautAsync(LigneModeleBulletin? ligne)
    {
        if (ligne is null || ligne.EstSysteme || ligne.EstParDefaut)
        {
            return;
        }

        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("choisir le modèle de bulletin par défaut"));
            return;
        }

        EffacerMessages();
        try
        {
            await _gestion.DefinirParDefautAsync(ligne.Id, CancellationToken.None);
            await ChargerAsync();
            Reussir($"« {ligne.Nom} » est le modèle par défaut de l'école.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecAction));
        }
    }

    [RelayCommand]
    private async Task ArchiverAsync(LigneModeleBulletin? ligne)
    {
        if (ligne is null || ligne.EstSysteme)
        {
            return;
        }

        if (!PeutGerer)
        {
            Echouer(GardeDroits.MessageRefus("retirer un modèle de bulletin"));
            return;
        }

        EffacerMessages();
        try
        {
            var confirme = await _modal.ConfirmerAsync(
                "Retirer ce modèle ?",
                $"Le modèle « {ligne.Nom} » ne sera plus proposé. Les bulletins déjà produits avec lui restent lisibles et inchangés.",
                ct => _gestion.ArchiverAsync(ligne.Id, ct),
                texteConfirmer: "Retirer", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir($"Le modèle « {ligne.Nom} » est retiré.");
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecAction));
        }
    }
}
