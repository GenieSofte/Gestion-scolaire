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
/// Section « Périodes » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : « Annuel », « Trimestre 1 »… Même principe que
/// <see cref="TypesFraisViewModel"/> : créer, renommer, supprimer (jamais utilisée) ou archiver (utilisée), restaurer. Le code technique n'est jamais saisi,
/// il se dérive du nom. L'ORDRE des périodes n'est pas modifiable en Phase 1 (il exige une nouvelle colonne, donc une migration — Phase 2) : elles sont
/// listées par ordre alphabétique.
/// </summary>
public sealed partial class PeriodesFraisViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les périodes n'ont pas pu être chargées sur ce poste.";
    private const string EchecCreation = "La période n'a pas pu être enregistrée sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecRenommage = "La période n'a pas pu être renommée sur ce poste. Rien n'a été modifié.";
    private const string EchecRetrait = "La période n'a pas pu être retirée de vos listes. Rien n'a été modifié.";
    private const string EchecRestauration = "La période n'a pas pu être restaurée. Rien n'a été modifié.";

    private readonly IPeriodeFraisRepository _periodes;
    private readonly IServiceDependants _dependants;
    private readonly IServiceModal _modal;

    private bool _libelleTouche;
    private bool _application;

    public PeriodesFraisViewModel(IPeriodeFraisRepository periodes, IServiceDependants? dependants = null, IServiceModal? modal = null)
    {
        _periodes = periodes;
        _dependants = dependants ?? new ServiceDependantsLocal();
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutCreer => GardeDroits.Autorise(CodesPermission.PeriodeFraisCreer);

    public bool PeutArchiver => GardeDroits.Autorise(CodesPermission.PeriodeFraisArchiver);

    public bool EstEnLectureSeule => !PeutCreer && !PeutArchiver;

    public bool FormulaireModifiable => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouter => PeutCreer && FormulaireModifiable;

    public bool AjoutActif => PeutAjouter && !EstEnCoursAjout;

    // ---------- Liste ----------

    public ObservableCollection<LignePeriodeFrais> Periodes { get; } = [];

    public ObservableCollection<LignePeriodeFrais> Archives { get; } = [];

    public bool EstVide => !EstEnCoursChargement && !ChargementEchoue && Periodes.Count == 0;

    public bool ADesArchives => Archives.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherListeArchives), nameof(TexteBasculeArchives))]
    public partial bool AfficherArchives { get; set; }

    public bool AfficherListeArchives => AfficherArchives && ADesArchives;

    public string TexteBasculeArchives => AfficherArchives ? "Masquer les archivées" : $"Afficher les archivées ({Archives.Count})";

    [RelayCommand]
    private void BasculerArchives() => AfficherArchives = !AfficherArchives;

    protected override void SurChargementTermine()
    {
        OnPropertyChanged(nameof(FormulaireModifiable));
        OnPropertyChanged(nameof(PeutAjouter));
        OnPropertyChanged(nameof(AjoutActif));
        OnPropertyChanged(nameof(EstVide));
        OnPropertyChanged(nameof(ADesArchives));
        OnPropertyChanged(nameof(AfficherListeArchives));
        OnPropertyChanged(nameof(TexteBasculeArchives));
    }

    // Deux chargements simultanés (celui de l'ouverture et celui de l'entrée dans l'onglet) videraient et rempliraient la liste l'un par-dessus l'autre.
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
            var toutes = await _periodes.ObtenirPeriodesFraisAsync(CancellationToken.None);
            var usages = await _dependants.UsagesPeriodesFraisAsync(CancellationToken.None);

            Periodes.Clear();
            Archives.Clear();
            foreach (var periode in toutes.OrderByDescending(p => p.Systeme).ThenBy(p => p.Libelle, StringComparer.CurrentCultureIgnoreCase))
            {
                var ligne = new LignePeriodeFrais(periode, usages.GetValueOrDefault(periode.Id, DependantsFrais.Aucun));
                (periode.EstArchive ? Archives : Periodes).Add(ligne);
            }
        }, EchecChargement);
    }

    // ---------- Création ----------

    [ObservableProperty]
    public partial string NouveauLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauLibelleErreur { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutActif))]
    public partial bool EstEnCoursAjout { get; set; }

    partial void OnNouveauLibelleChanged(string value)
    {
        if (_application) return;

        _libelleTouche = true;
        Valider();
    }

    private List<PeriodeFraisExistante> Existantes() => Periodes.Select(p => new PeriodeFraisExistante(p.Id, p.Libelle, p.EstSysteme)).ToList();

    private ResultatValidation Valider()
    {
        var resultat = ReglesPeriodeFrais.Valider(NouveauLibelle, Existantes());
        NouveauLibelleErreur = _libelleTouche ? resultat.Erreur(ReglesPeriodeFrais.ChampLibelle) : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterAsync()
    {
        if (!PeutAjouter)
        {
            return;
        }

        _libelleTouche = true;
        if (!Valider().EstValide)
        {
            Echouer("Corrigez le nom signalé en rouge avant d'ajouter la période.");
            return;
        }

        EstEnCoursAjout = true;
        EffacerMessages();
        try
        {
            var libelle = TexteNormalise.Nettoyer(NouveauLibelle);
            await _periodes.CreerPeriodeFraisAsync(new CreerPeriodeFraisApiRequest(string.Empty, libelle), CancellationToken.None);

            _application = true;
            try
            {
                NouveauLibelle = string.Empty;
                NouveauLibelleErreur = null;
            }
            finally
            {
                _application = false;
            }

            _libelleTouche = false;
            await ChargerAsync();
            Reussir($"La période « {libelle} » est ajoutée. Vous pouvez maintenant lui fixer un tarif pour chaque niveau.");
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

    // ---------- Renommer ----------

    [RelayCommand]
    private async Task RenommerAsync(LignePeriodeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifiee)
        {
            return;
        }

        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("renommer une période de frais"));
            return;
        }

        EffacerMessages();
        var actives = Existantes();
        var modal = new RenommerElementFraisViewModel(
            "Renommer la période", "Nom de la période", ligne.Libelle,
            "Les tarifs et les échéanciers déjà créés suivent le nouveau nom.",
            texte => ReglesPeriodeFrais.Valider(texte, actives, ignorerId: ligne.Id, creation: false).Erreur(ReglesPeriodeFrais.ChampLibelle),
            (texte, ct) => _periodes.RenommerPeriodeFraisAsync(ligne.Id, texte, ct),
            EchecRenommage);

        if (await _modal.OuvrirAsync(modal) == true)
        {
            await ChargerAsync();
            Reussir($"La période « {ligne.Libelle} » s'appelle maintenant « {modal.ValeurEnregistree} ».");
        }
    }

    // ---------- Supprimer ou archiver ----------

    private static string TarifsRetires(int tarifs) => tarifs == 1 ? "Son tarif sera retiré." : $"Ses {tarifs} tarifs seront retirés.";

    [RelayCommand]
    private async Task RetirerAsync(LignePeriodeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifiee)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus(ligne.Usage.EstInutilise ? "supprimer une période de frais" : "archiver une période de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            var usage = await _dependants.PourPeriodeFraisAsync(ligne.Id, CancellationToken.None);
            var inutilisee = usage.EstInutilise;

            var titre = inutilisee ? "Supprimer cette période ?" : "Archiver cette période ?";
            var message = inutilisee
                ? $"« {ligne.Libelle} » n'a jamais servi : elle sera retirée de vos listes. En cas d'erreur, vous pourrez la restaurer depuis « Archivées »."
                : $"« {ligne.Libelle} » est utilisée par {usage.Enumeration()}. Elle sera archivée : cachée des listes, mais conservée dans l'historique des échéanciers déjà créés."
                  + (usage.Tarifs > 0 ? " " + TarifsRetires(usage.Tarifs) : string.Empty);

            var confirme = await _modal.ConfirmerAsync(
                titre, message, ct => _periodes.ArchiverPeriodeFraisAsync(ligne.Id, ct),
                texteConfirmer: inutilisee ? "Supprimer" : "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir(inutilisee
                    ? $"La période « {ligne.Libelle} » est supprimée."
                    : $"La période « {ligne.Libelle} » est archivée" + (usage.Tarifs > 0 ? $" ; {(usage.Tarifs == 1 ? "son tarif est retiré" : $"ses {usage.Tarifs} tarifs sont retirés")}." : "."));
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRetrait));
        }
    }

    // ---------- Restaurer ----------

    [RelayCommand]
    private async Task RestaurerAsync(LignePeriodeFrais? ligne)
    {
        if (ligne is null || !ligne.EstArchive)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("restaurer une période de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            await _periodes.RestaurerPeriodeFraisAsync(ligne.Id, CancellationToken.None);
            await ChargerAsync();
            Reussir($"La période « {ligne.Libelle} » est de nouveau disponible. Ses anciens tarifs n'ont pas été rétablis : fixez-les dans l'onglet Tarifs.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRestauration));
        }
    }
}
