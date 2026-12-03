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
/// Section « Types de frais » de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1). Les types (Scolarité, Inscription, Cantine…) se créent
/// ici, se renomment, et se retirent avec le bon mot :
/// <list type="bullet">
/// <item><b>Supprimer</b> un type qui n'a jamais servi (aucun tarif, aucun échéancier) : l'erreur de saisie se corrige en un geste ;</item>
/// <item><b>Archiver</b> un type utilisé : il disparaît des listes mais reste dans l'historique des échéanciers déjà créés ; ses tarifs sont retirés avec lui,
/// l'utilisateur en est prévenu AVANT de confirmer ;</item>
/// <item><b>Restaurer</b> un type archivé depuis la liste « Archivés ».</item>
/// </list>
/// Un type fourni par GénieSchool ne se modifie pas : il porte un repère au lieu d'un bouton absent sans explication.
/// </summary>
public sealed partial class TypesFraisViewModel : SectionParametresViewModelBase
{
    private const string EchecChargement = "Les types de frais n'ont pas pu être chargés sur ce poste.";
    private const string EchecCreation = "Le type de frais n'a pas pu être enregistré sur ce poste. Réessayez ; si le problème persiste, contactez l'assistance.";
    private const string EchecRenommage = "Le type de frais n'a pas pu être renommé sur ce poste. Rien n'a été modifié.";
    private const string EchecRecurrence = "Le type de frais n'a pas pu être modifié sur ce poste. Rien n'a été modifié.";
    private const string EchecRetrait = "Le type de frais n'a pas pu être retiré de vos listes. Rien n'a été modifié.";
    private const string EchecRestauration = "Le type de frais n'a pas pu être restauré. Rien n'a été modifié.";

    private readonly ITypeFraisRepository _types;
    private readonly IServiceDependants _dependants;
    private readonly IServiceModal _modal;
    private readonly IServiceReglagesTypeFrais _reglages;

    private bool _nomTouche;
    private bool _application;

    public TypesFraisViewModel(ITypeFraisRepository types, IServiceDependants? dependants = null, IServiceModal? modal = null, IServiceReglagesTypeFrais? reglages = null)
    {
        _reglages = reglages ?? new ServiceReglagesTypeFraisLocal();
        _types = types;
        _dependants = dependants ?? new ServiceDependantsLocal();
        _modal = modal ?? ServiceModal.Instance;

        _ = ChargerAsync();
    }

    // ---------- Droits ----------

    public bool PeutCreer => GardeDroits.Autorise(CodesPermission.TypeFraisCreer);

    public bool PeutArchiver => GardeDroits.Autorise(CodesPermission.TypeFraisArchiver);

    public bool EstEnLectureSeule => !PeutCreer && !PeutArchiver;

    public bool FormulaireModifiable => !EstEnCoursChargement && !ChargementEchoue;

    public bool PeutAjouter => PeutCreer && FormulaireModifiable;

    public bool AjoutActif => PeutAjouter && !EstEnCoursAjout;

    // ---------- Liste ----------

    /// <summary>Les types actifs : fournis par GénieSchool d'abord, puis les vôtres, chacun par ordre alphabétique.</summary>
    public ObservableCollection<LigneTypeFrais> Types { get; } = [];

    public ObservableCollection<LigneTypeFrais> Archives { get; } = [];

    /// <summary>Vrai quand la liste est chargée et ne contient aucun type : l'écran explique alors quoi faire.</summary>
    public bool EstVide => !EstEnCoursChargement && !ChargementEchoue && Types.Count == 0;

    public bool ADesArchives => Archives.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherListeArchives), nameof(TexteBasculeArchives))]
    public partial bool AfficherArchives { get; set; }

    public bool AfficherListeArchives => AfficherArchives && ADesArchives;

    public string TexteBasculeArchives => AfficherArchives ? "Masquer les archivés" : $"Afficher les archivés ({Archives.Count})";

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
            var tous = await _types.ObtenirTypesFraisAsync(CancellationToken.None);
            var usages = await _dependants.UsagesTypesFraisAsync(CancellationToken.None);

            Types.Clear();
            Archives.Clear();
            foreach (var type in tous.OrderByDescending(t => t.Systeme).ThenBy(t => t.Nom, StringComparer.CurrentCultureIgnoreCase))
            {
                var ligne = new LigneTypeFrais(type, usages.GetValueOrDefault(type.Id, DependantsFrais.Aucun));
                (type.EstArchive ? Archives : Types).Add(ligne);
            }
        }, EchecChargement);
    }

    // ---------- Création ----------

    [ObservableProperty]
    public partial string NouveauNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NouveauNomErreur { get; set; }

    /// <summary>Vrai : payé à chaque période (Scolarité, Cantine) ; faux : payé une seule fois par an (Inscription, Tenue).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NouveauAnnuel))]
    public partial bool NouveauRecurrent { get; set; } = true;

    public bool NouveauAnnuel => !NouveauRecurrent;

    [RelayCommand]
    private void ChoisirRecurrence(bool recurrent) => NouveauRecurrent = recurrent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AjoutActif))]
    public partial bool EstEnCoursAjout { get; set; }

    partial void OnNouveauNomChanged(string value)
    {
        if (_application) return;

        _nomTouche = true;
        Valider();
    }

    private List<TypeFraisExistant> Existants() => Types.Select(t => new TypeFraisExistant(t.Id, t.Nom, t.EstSysteme)).ToList();

    private ResultatValidation Valider()
    {
        var resultat = ReglesTypeFrais.Valider(NouveauNom, Existants());
        NouveauNomErreur = _nomTouche ? resultat.Erreur(ReglesTypeFrais.ChampNom) : null;
        return resultat;
    }

    [RelayCommand]
    private async Task AjouterAsync()
    {
        if (!PeutAjouter)
        {
            return;
        }

        _nomTouche = true;
        if (!Valider().EstValide)
        {
            Echouer("Corrigez le nom signalé en rouge avant d'ajouter le type de frais.");
            return;
        }

        EstEnCoursAjout = true;
        EffacerMessages();
        try
        {
            var nom = TexteNormalise.Nettoyer(NouveauNom);
            await _types.CreerTypeFraisAsync(new CreerTypeFraisApiRequest(nom, null, Obligatoire: false, Recurrent: NouveauRecurrent, MontantDefaut: null), CancellationToken.None);

            _application = true;
            try
            {
                NouveauNom = string.Empty;
                NouveauNomErreur = null;
                NouveauRecurrent = true;
            }
            finally
            {
                _application = false;
            }

            _nomTouche = false;
            await ChargerAsync();
            // Travail 2c : un obligatoire sans tarif est refusé, donc un nouveau type naît facultatif.
            Reussir($"Le type de frais « {nom} » est ajouté, facultatif. Fixez son tarif pour chaque niveau, puis rendez-le obligatoire pour le facturer à tous les élèves.");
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
    private async Task RenommerAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifie)
        {
            return;
        }

        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("renommer un type de frais"));
            return;
        }

        EffacerMessages();
        var actifs = Existants();
        var modal = new RenommerElementFraisViewModel(
            "Renommer le type de frais", "Nom du type de frais", ligne.Nom,
            "Les tarifs et les échéanciers déjà créés suivent le nouveau nom.",
            texte => ReglesTypeFrais.Valider(texte, actifs, ignorerId: ligne.Id, creation: false).Erreur(ReglesTypeFrais.ChampNom),
            (texte, ct) => _types.RenommerTypeFraisAsync(ligne.Id, texte, ct),
            EchecRenommage);

        if (await _modal.OuvrirAsync(modal) == true)
        {
            await ChargerAsync();
            Reussir($"Le type de frais « {ligne.Nom} » s'appelle maintenant « {modal.ValeurEnregistree} ».");
        }
    }

    // ---------- Payé à chaque période / une fois par an ----------

    [RelayCommand]
    private async Task ChangerRecurrenceAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifie)
        {
            return;
        }

        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("modifier un type de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            var recurrent = !ligne.Type.Recurrent;
            await _types.DefinirRecurrenceTypeFraisAsync(ligne.Id, recurrent, CancellationToken.None);
            await ChargerAsync();
            Reussir(recurrent
                ? $"« {ligne.Nom} » est maintenant payé à chaque période : fixez son tarif pour chaque période dans l'onglet Tarifs."
                : $"« {ligne.Nom} » est maintenant payé une seule fois par an : il n'apparaît plus que dans la période annuelle. Ses tarifs déjà saisis sur d'autres périodes restent visibles dans « anciens tarifs ».");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRecurrence));
        }
    }

    // ---------- Classes et dates limites (Travail 2c) ----------

    [RelayCommand]
    private async Task OuvrirReglagesAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || ligne.EstArchive) return;
        EffacerMessages();
        var modal = new ReglagesTypeFraisViewModel(_reglages, ligne.Id, ligne.Nom, GardeDroits.Autorise(CodesPermission.FraisParametrer));
        await modal.ChargerAsync();
        await _modal.OuvrirAsync(modal);
    }

    // ---------- Obligatoire / facultatif (Travail 2c) ----------

    private const string EchecCategorie = "La catégorie du type de frais n'a pas pu être modifiée. Rien n'a été modifié.";

    [RelayCommand]
    private async Task ChangerCategorieAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifie)
        {
            return;
        }

        if (!PeutCreer)
        {
            Echouer(GardeDroits.MessageRefus("modifier un type de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            var obligatoire = !ligne.EstObligatoire;
            var factures = await _types.DefinirObligatoireTypeFraisAsync(ligne.Id, obligatoire, CancellationToken.None);
            await ChargerAsync();
            Reussir(!obligatoire
                ? $"« {ligne.Nom} » est maintenant facultatif : il s'ajoute élève par élève. Les frais déjà facturés restent."
                : factures == 0
                    ? $"« {ligne.Nom} » est maintenant obligatoire : chaque nouvel élève de ses niveaux le reçoit d'office."
                    : $"« {ligne.Nom} » est maintenant obligatoire : {factures} frais {(factures > 1 ? "ont été facturés" : "a été facturé")} aux élèves déjà inscrits.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecCategorie));
        }
    }

    // ---------- Supprimer ou archiver ----------

    private static string TarifsRetires(int tarifs) => tarifs == 1 ? "Son tarif sera retiré." : $"Ses {tarifs} tarifs seront retirés.";

    [RelayCommand]
    private async Task RetirerAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || !ligne.PeutEtreModifie)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus(ligne.Usage.EstInutilise ? "supprimer un type de frais" : "archiver un type de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            // Relu au moment d'agir : un tarif ou un échéancier a pu apparaître depuis l'affichage de la liste.
            var usage = await _dependants.PourTypeFraisAsync(ligne.Id, CancellationToken.None);
            var inutilise = usage.EstInutilise;

            var titre = inutilise ? "Supprimer ce type de frais ?" : "Archiver ce type de frais ?";
            var message = inutilise
                ? $"« {ligne.Nom} » n'a jamais servi : il sera retiré de vos listes. En cas d'erreur, vous pourrez le restaurer depuis « Archivés »."
                : $"« {ligne.Nom} » est utilisé par {usage.Enumeration()}. Il sera archivé : caché des listes, mais conservé dans l'historique des échéanciers déjà créés."
                  + (usage.Tarifs > 0 ? " " + TarifsRetires(usage.Tarifs) : string.Empty);

            var confirme = await _modal.ConfirmerAsync(
                titre, message, ct => _types.ArchiverTypeFraisAsync(ligne.Id, ct),
                texteConfirmer: inutilise ? "Supprimer" : "Archiver", destructif: true);

            if (confirme)
            {
                await ChargerAsync();
                Reussir(inutilise
                    ? $"Le type de frais « {ligne.Nom} » est supprimé."
                    : $"Le type de frais « {ligne.Nom} » est archivé" + (usage.Tarifs > 0 ? $" ; {(usage.Tarifs == 1 ? "son tarif est retiré" : $"ses {usage.Tarifs} tarifs sont retirés")}." : "."));
            }
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRetrait));
        }
    }

    // ---------- Restaurer ----------

    [RelayCommand]
    private async Task RestaurerAsync(LigneTypeFrais? ligne)
    {
        if (ligne is null || !ligne.EstArchive)
        {
            return;
        }

        if (!PeutArchiver)
        {
            Echouer(GardeDroits.MessageRefus("restaurer un type de frais"));
            return;
        }

        EffacerMessages();
        try
        {
            await _types.RestaurerTypeFraisAsync(ligne.Id, CancellationToken.None);
            await ChargerAsync();
            Reussir($"Le type de frais « {ligne.Nom} » est de nouveau disponible. Ses anciens tarifs n'ont pas été rétablis : fixez-les dans l'onglet Tarifs.");
        }
        catch (Exception ex)
        {
            Echouer(Traduire(ex, EchecRestauration));
        }
    }
}
