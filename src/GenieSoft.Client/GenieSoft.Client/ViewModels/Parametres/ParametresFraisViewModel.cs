using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Onglet « Frais de scolarité » de Paramètres (parametres.html:284-349),
/// extrait de ParametresViewModel (découpage du 2026-09-28) : grille
/// tarifaire (montant par défaut pour une combinaison type de frais ×
/// période × secteur × type d'enseignement). Revue complète du 2026-10-08
/// (RAPPORT.md §74, audit équipe pluridisciplinaire) : tarification par
/// niveau de classe (retour utilisateur — les établissements privés
/// tarifient réellement par niveau, ex. Terminale ≠ 6ème), validation par
/// champ, messages de succès/échec différenciés, borne supérieure sur le
/// montant (Garde.Montant, jusqu'ici absente côté domaine pour cette
/// entité).
/// </summary>
public partial class ParametresFraisViewModel : ViewModelBase
{
    /// <summary>Même borne que GenieSoft.Domain.Common.Garde.Montant(montant, 12, 2, ...) —
    /// reproduite ici pour un retour immédiat, avant même l'appel au service.</summary>
    private const decimal MontantMaximum = 9_999_999_999.99m;

    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IGrilleTarifaireRepository _serviceGrillesTarifaires;
    private readonly INiveauClasseRepository _serviceNiveauxClasses;

    public ParametresFraisViewModel(
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais,
        IGrilleTarifaireRepository serviceGrillesTarifaires, INiveauClasseRepository serviceNiveauxClasses)
    {
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceGrillesTarifaires = serviceGrillesTarifaires;
        _serviceNiveauxClasses = serviceNiveauxClasses;

        _ = ChargerGrillesTarifairesAsync();
    }

    // Grille réelle (GET/POST /api/grilles-tarifaires) : montant par défaut
    // pour une combinaison type de frais × période × secteur × type
    // d'enseignement × niveau (optionnel). GrillesTarifaires reste une
    // collection de projections d'affichage (GrilleTarifaireLigne) pour ne
    // pas modifier le DataTemplate existant ; AjouterGrilleTarifaireAsync
    // reconstruit la ligne après coup.
    public ObservableCollection<GrilleTarifaireLigne> GrillesTarifaires { get; } = [];

    public ObservableCollection<TypeFraisApiDto> TypesFraisDisponibles { get; } = [];
    public ObservableCollection<PeriodeFraisApiDto> PeriodesFraisDisponibles { get; } = [];

    /// <summary>Niveaux de classe de l'établissement (même source que l'onglet
    /// Académique), pour le sélecteur optionnel "Niveau" du formulaire —
    /// aucune case ne pilote de filtre archivé/actif ici : NiveauClasseApiDto
    /// n'expose pas ce concept (ObtenirNiveauxClassesAsync ne renvoie déjà que
    /// les niveaux actifs, voir EfNiveauClasseRepository/LocalNiveauClasseRepository).</summary>
    public ObservableCollection<NiveauClasseApiDto> NiveauxDisponibles { get; } = [];

    [ObservableProperty]
    public partial TypeFraisApiDto? TypeFraisSelectionne { get; set; }

    [ObservableProperty]
    public partial string? TypeFraisErreur { get; set; }

    [ObservableProperty]
    public partial PeriodeFraisApiDto? PeriodeFraisSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? PeriodeFraisErreur { get; set; }

    // ---------- Création à la volée d'un type de frais / d'une période ----------
    //
    // Ajoutée le 2026-10-12 (demande utilisateur) : jusqu'ici, cet onglet ne
    // permettait que de PIOCHER un type/une période déjà existants (ComboBox),
    // jamais d'en créer un nouveau — il fallait passer par la modale "Assigner
    // des frais" (Finances). Même patron de création que là-bas
    // (AssignerFraisViewModel.AjouterTypeAsync/AjouterPeriodeAsync), dupliqué
    // ici volontairement : les deux écrans ont des listes/sélections locales
    // indépendantes (TypesFraisDisponibles/PeriodesFraisDisponibles ici,
    // TypesDisponibles/PeriodesDisponibles là-bas), pas de ViewModel partagé
    // existant pour factoriser sans un refactor plus large.

    [ObservableProperty]
    public partial string NouveauTypeNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurNouveauType { get; set; }

    [ObservableProperty]
    public partial string? MessageAjoutType { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutType { get; set; }

    [ObservableProperty]
    public partial string NouvellePeriodeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ErreurNouvellePeriode { get; set; }

    [ObservableProperty]
    public partial string? MessageAjoutPeriode { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutPeriode { get; set; }

    [ObservableProperty]
    public partial bool NouvelleGrilleSecteurEstPublic { get; set; } = true;

    [ObservableProperty]
    public partial bool NouvelleGrilleTypeEstGeneral { get; set; } = true;

    /// <summary><see langword="null"/> = tarif générique pour tout le secteur
    /// × type d'enseignement (comportement d'origine, inchangé) ; un niveau
    /// sélectionné rend cette grille spécifique à ce niveau, prioritaire sur
    /// la générique (voir ResoudreMontantGrilleTarifaireHandler côté
    /// Application, consommé par AssignerFraisViewModel).</summary>
    [ObservableProperty]
    public partial NiveauClasseApiDto? NouvelleGrilleNiveauSelectionne { get; set; }

    [ObservableProperty]
    public partial decimal? NouvelleGrilleMontant { get; set; }

    [ObservableProperty]
    public partial string? NouvelleGrilleMontantErreur { get; set; }

    /// <summary>Message d'échec de l'OPÉRATION (appel réseau/domaine — ex.
    /// doublon de combinaison, échec de chargement) : distinct des erreurs
    /// de champ ci-dessus, qui ne nécessitent aucun aller-retour pour être
    /// détectées.</summary>
    [ObservableProperty]
    public partial string? ErreurGrilleTarifaire { get; set; }

    [ObservableProperty]
    public partial string? MessageSuccesGrilleTarifaire { get; set; }

    [ObservableProperty]
    public partial bool EstEnCoursAjoutGrilleTarifaire { get; set; }

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPublic() => NouvelleGrilleSecteurEstPublic = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleSecteurPrive() => NouvelleGrilleSecteurEstPublic = false;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeGeneral() => NouvelleGrilleTypeEstGeneral = true;

    [RelayCommand]
    private void DefinirNouvelleGrilleTypeProfessionnel() => NouvelleGrilleTypeEstGeneral = false;

    private async Task ChargerGrillesTarifairesAsync()
    {
        try
        {
            // Les types/périodes archivés (2026-10-06, audit dédié à "Assigner des
            // frais") sont exclus de ces deux sélecteurs — une grille tarifaire ne
            // doit plus pouvoir être créée avec une référence qu'un établissement
            // a volontairement retirée.
            TypesFraisDisponibles.Clear();
            foreach (var type in await _serviceTypesFrais.ObtenirTypesFraisAsync(CancellationToken.None))
                if (!type.EstArchive) TypesFraisDisponibles.Add(type);
            TypeFraisSelectionne = TypesFraisDisponibles.FirstOrDefault();

            PeriodesFraisDisponibles.Clear();
            foreach (var periode in await _servicePeriodesFrais.ObtenirPeriodesFraisAsync(CancellationToken.None))
                if (!periode.EstArchive) PeriodesFraisDisponibles.Add(periode);
            PeriodeFraisSelectionnee = PeriodesFraisDisponibles.FirstOrDefault();

            NiveauxDisponibles.Clear();
            foreach (var niveau in await _serviceNiveauxClasses.ObtenirNiveauxClassesAsync(CancellationToken.None))
                NiveauxDisponibles.Add(niveau);

            GrillesTarifaires.Clear();
            foreach (var grille in await _serviceGrillesTarifaires.ObtenirGrillesTarifairesAsync(CancellationToken.None))
                GrillesTarifaires.Add(ProjeterGrilleTarifaire(grille));
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurGrilleTarifaire = TraducteurErreurs.VersMessageHumain(ex);
        }
    }

    [RelayCommand]
    private async Task AjouterTypeFraisAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauTypeNom))
        {
            ErreurNouveauType = "Entrez un nom avant d'ajouter.";
            return;
        }

        var nom = NouveauTypeNom.Trim();
        if (TypesFraisDisponibles.Any(t => NormaliserPourComparaison(t.Nom) == NormaliserPourComparaison(nom)))
        {
            ErreurNouveauType = $"Un type de frais nommé « {nom} » existe déjà — sélectionnez-le dans la liste.";
            return;
        }

        ErreurNouveauType = null;
        MessageAjoutType = null;
        EstEnCoursAjoutType = true;
        try
        {
            var id = await _serviceTypesFrais.CreerTypeFraisAsync(
                new CreerTypeFraisApiRequest(nom, null, Obligatoire: true, Recurrent: true, MontantDefaut: null), CancellationToken.None);

            var nouveau = new TypeFraisApiDto(id, nom, null, true, true, null, Systeme: false, EtablissementId: null);
            TypesFraisDisponibles.Add(nouveau);
            TypeFraisSelectionne = nouveau;
            NouveauTypeNom = string.Empty;
            MessageAjoutType = $"Type de frais « {nom} » ajouté.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurNouveauType = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurNouveauType = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurNouveauType = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutType = false;
        }
    }

    [RelayCommand]
    private async Task AjouterPeriodeFraisAsync()
    {
        if (string.IsNullOrWhiteSpace(NouvellePeriodeLibelle))
        {
            ErreurNouvellePeriode = "Entrez un nom avant d'ajouter.";
            return;
        }

        var libelle = NouvellePeriodeLibelle.Trim();
        if (PeriodesFraisDisponibles.Any(p => NormaliserPourComparaison(p.Libelle) == NormaliserPourComparaison(libelle)))
        {
            ErreurNouvellePeriode = $"Une période nommée « {libelle} » existe déjà — sélectionnez-la dans la liste.";
            return;
        }

        ErreurNouvellePeriode = null;
        MessageAjoutPeriode = null;
        EstEnCoursAjoutPeriode = true;
        try
        {
            var code = DeriverCode(libelle);
            var id = await _servicePeriodesFrais.CreerPeriodeFraisAsync(new CreerPeriodeFraisApiRequest(code, libelle), CancellationToken.None);

            var nouvelle = new PeriodeFraisApiDto(id, code, libelle, Systeme: false, EtablissementId: null);
            PeriodesFraisDisponibles.Add(nouvelle);
            PeriodeFraisSelectionnee = nouvelle;
            NouvellePeriodeLibelle = string.Empty;
            MessageAjoutPeriode = $"Période « {libelle} » ajoutée.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurNouvellePeriode = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurNouvellePeriode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurNouvellePeriode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutPeriode = false;
        }
    }

    private static string NormaliserPourComparaison(string valeur) =>
        string.Join(' ', valeur.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    /// <summary>Dérive un code technique à partir d'un libellé saisi librement (ex. "Trimestre 1"
    /// -> "TRIMESTRE_1") — même règle que AssignerFraisViewModel.DeriverCode : CreerPeriodeFraisApiRequest
    /// exige un code non vide, jamais saisi séparément ici pour garder ce formulaire à un seul champ.</summary>
    private static string DeriverCode(string libelle)
    {
        var builder = new StringBuilder();
        foreach (var caractere in libelle.ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(caractere)) builder.Append(caractere);
            else if (builder.Length > 0 && builder[^1] != '_') builder.Append('_');
        }

        var code = builder.ToString().Trim('_');
        if (code.Length > 30) code = code[..30];
        return code.Length > 0 ? code : $"PERIODE_{Guid.NewGuid():N}"[..15];
    }

    private static GrilleTarifaireLigne ProjeterGrilleTarifaire(GrilleTarifaireApiDto grille) => new(
        grille.Id,
        $"{grille.TypeFraisNom} — {grille.PeriodeFraisLibelle}",
        grille.Secteur == SecteurApi.Public ? "Public" : "Privé",
        [grille.TypeEnseignement == TypeEnseignementApi.General ? "Général" : "Professionnel"],
        grille.NiveauClasseNom,
        $"{grille.Montant:N0} FCFA".Replace(",", " "),
        grille.Montant);

    /// <summary>Valide chaque champ du formulaire indépendamment (RAPPORT.md §74) —
    /// le niveau reste volontairement sans validation, il est toujours optionnel.
    /// Renvoie faux si au moins un champ est en erreur.</summary>
    private bool Valider()
    {
        TypeFraisErreur = TypeFraisSelectionne is null ? "Sélectionnez un type de frais." : null;
        PeriodeFraisErreur = PeriodeFraisSelectionnee is null ? "Sélectionnez une période." : null;
        NouvelleGrilleMontantErreur = NouvelleGrilleMontant is null or <= 0 ? "Le montant doit être strictement positif."
            : NouvelleGrilleMontant > MontantMaximum ? "Le montant ne peut pas dépasser 9 999 999 999,99."
            : null;

        return TypeFraisErreur is null && PeriodeFraisErreur is null && NouvelleGrilleMontantErreur is null;
    }

    [RelayCommand]
    private async Task AjouterGrilleTarifaireAsync()
    {
        MessageSuccesGrilleTarifaire = null;
        if (!Valider())
        {
            ErreurGrilleTarifaire = "Corrigez les champs en rouge avant d'ajouter.";
            return;
        }

        EstEnCoursAjoutGrilleTarifaire = true;
        ErreurGrilleTarifaire = null;
        try
        {
            var secteur = NouvelleGrilleSecteurEstPublic ? SecteurApi.Public : SecteurApi.Prive;
            var type = NouvelleGrilleTypeEstGeneral ? TypeEnseignementApi.General : TypeEnseignementApi.Professionnel;
            var montant = NouvelleGrilleMontant!.Value;
            var niveau = NouvelleGrilleNiveauSelectionne;

            var id = await _serviceGrillesTarifaires.CreerGrilleTarifaireAsync(
                new CreerGrilleTarifaireApiRequest(TypeFraisSelectionne!.Id, PeriodeFraisSelectionnee!.Id, secteur, type, montant, niveau?.Id),
                CancellationToken.None);

            GrillesTarifaires.Add(ProjeterGrilleTarifaire(new GrilleTarifaireApiDto(
                id, TypeFraisSelectionne.Id, TypeFraisSelectionne.Nom, PeriodeFraisSelectionnee!.Id, PeriodeFraisSelectionnee.Libelle,
                secteur, type, montant, niveau?.Id, niveau?.Nom)));
            NouvelleGrilleMontant = null;
            NouvelleGrilleNiveauSelectionne = null;
            MessageSuccesGrilleTarifaire = "Grille tarifaire ajoutée avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurGrilleTarifaire = ex.Message;
        }
        catch (DomainException ex)
        {
            // Corrige un trou du même genre que le bug "coefficient en
            // double" (2026-10-01, ViewModels/Matieres/MatieresFicheViewModel) :
            // ServiceGrillesTarifairesLocal.CreerGrilleTarifaireAsync lève
            // DomainException pour un doublon (type de frais + période +
            // secteur + type d'enseignement + niveau), jamais
            // AppelApiEchoueException — ce catch manquait, trouvé en
            // balayant le projet pour la même classe de bug après le
            // correctif des coefficients.
            ErreurGrilleTarifaire = ex.Message;
        }
        catch (Exception ex)
        {
            ErreurGrilleTarifaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutGrilleTarifaire = false;
        }
    }

    /// <summary>"Modifier" (menu "…" de chaque grille) : ouvre la modale de
    /// changement de montant et recharge la liste si elle a été enregistrée.</summary>
    [RelayCommand]
    private async Task ModifierGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var vm = new ModifierGrilleTarifaireViewModel(grille, _serviceGrillesTarifaires);
        var enregistre = await ServiceModal.Instance.OuvrirAsync(vm);
        if (enregistre == true)
        {
            await ChargerGrillesTarifairesAsync();
            MessageSuccesGrilleTarifaire = "Montant modifié avec succès.";
        }
    }

    /// <summary>"Archiver" (menu "…" de chaque grille) : supprime
    /// logiquement la grille (DELETE /api/grilles-tarifaires/{id}), avec confirmation.</summary>
    [RelayCommand]
    private async Task ArchiverGrilleTarifaireAsync(GrilleTarifaireLigne grille)
    {
        var confirme = await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cette grille tarifaire ?",
            $"{grille.Nom} sera archivée et ne sera plus visible dans la liste.",
            ct => _serviceGrillesTarifaires.ArchiverGrilleTarifaireAsync(grille.Id, ct),
            texteConfirmer: "Archiver",
            destructif: true);

        if (confirme)
        {
            await ChargerGrillesTarifairesAsync();
            MessageSuccesGrilleTarifaire = "Grille tarifaire archivée avec succès.";
        }
    }
}
