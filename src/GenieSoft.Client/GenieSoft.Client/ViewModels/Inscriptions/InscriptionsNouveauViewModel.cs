using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Inscriptions;

/// <summary>
/// Alimente InscriptionsNouveauView, appelant réellement POST /api/inscriptions.
///
/// Cet écran n'existe dans AUCUNE maquette d'origine : ni eleves.html/
/// eleves-fiche.html, ni classes.html/classes-fiche.html ne prévoient de
/// formulaire pour inscrire un élève dans une classe (seule une
/// "Désinscription" inerte figure sur ElevesFicheView, jamais l'inverse).
/// Découvert comme un vrai trou fonctionnel en branchant Présences (l'appel
/// a besoin d'inscriptions réelles pour lister les élèves d'une classe) :
/// construit ici à la demande de l'utilisateur, sans maquette de référence —
/// un formulaire minimal à 4 champs, tous exigés par CreerInscriptionCommand
/// (Élève, Classe, Année scolaire, Type d'inscription).
///
/// Recommandation d'équipe du 2026-10-02 : champ Élève rendu filtrant
/// (<see cref="TermeRechercheEleve"/>/<see cref="ElevesFiltres"/>) plutôt que
/// de filtrer par classe choisie — un établissement de plus de 1000 élèves
/// rendait le menu déroulant plat impraticable. Filtrer par classe a été
/// explicitement écarté : à l'inscription "Nouvelle", l'élève n'a encore
/// AUCUNE classe, et pour "Transfert" ce serait sa classe ACTUELLE (celle
/// qu'il quitte) qu'il faudrait filtrer, pas celle choisie ici (celle qu'il
/// rejoint) — deux logiques différentes pour un seul champ, pour un gain qui
/// ne couvrirait qu'1 cas sur 3. Même patron de recherche que
/// ElevesListeViewModel.AppliquerFiltre (Nom/Prénom/Matricule, insensible à
/// la casse).
/// </summary>
public partial class InscriptionsNouveauViewModel : ViewModelBase
{
    private readonly IInscriptionRepository _serviceInscriptions;
    private readonly IEleveRepository _serviceEleves;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnneesScolaires;

    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Nouvelle inscription", true),
    ];

    public ObservableCollection<EleveApiDto> ElevesDisponibles { get; } = [];
    public ObservableCollection<ClasseApiDto> ClassesDisponibles { get; } = [];
    public ObservableCollection<AnneeScolaireApiDto> AnneesDisponibles { get; } = [];

    /// <summary>Vue filtrée d'<see cref="ElevesDisponibles"/>, recalculée
    /// depuis elle à chaque frappe dans <see cref="TermeRechercheEleve"/> —
    /// jamais l'inverse. C'est elle, pas ElevesDisponibles, que le ComboBox
    /// Élève affiche.</summary>
    public ObservableCollection<EleveApiDto> ElevesFiltres { get; } = [];

    [ObservableProperty]
    public partial string TermeRechercheEleve { get; set; } = string.Empty;

    partial void OnTermeRechercheEleveChanged(string value) => AppliquerFiltreEleves();

    private void AppliquerFiltreEleves()
    {
        var visibles = string.IsNullOrWhiteSpace(TermeRechercheEleve)
            ? ElevesDisponibles.AsEnumerable()
            : ElevesDisponibles.Where(e =>
                e.Nom.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase) ||
                e.Prenom.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase) ||
                e.NumeroMatricule.Contains(TermeRechercheEleve, StringComparison.OrdinalIgnoreCase));

        ElevesFiltres.Clear();
        foreach (var eleve in visibles) ElevesFiltres.Add(eleve);
    }

    [ObservableProperty]
    public partial bool EstChargementReferences { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? EleveErreur { get; set; }

    [ObservableProperty]
    public partial ClasseApiDto? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? ClasseErreur { get; set; }

    [ObservableProperty]
    public partial AnneeScolaireApiDto? AnneeSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? AnneeErreur { get; set; }

    /// <summary>Index du ComboBox Type d'inscription (0=Nouvelle,
    /// 1=Réinscription, 2=Transfert — même correspondance directe que
    /// ClassesNouveauViewModel.CycleIndex avec CycleApi).</summary>
    [ObservableProperty]
    public partial int TypeInscriptionIndex { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    partial void OnEleveSelectionneChanged(EleveApiDto? value) => MarquerModifie();
    partial void OnClasseSelectionneeChanged(ClasseApiDto? value) => MarquerModifie();
    partial void OnAnneeSelectionneeChanged(AnneeScolaireApiDto? value) => MarquerModifie();
    partial void OnTypeInscriptionIndexChanged(int value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public InscriptionsNouveauViewModel()
        : this(ConteneurApplication.Fournisseur.GetRequiredService<IInscriptionRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IEleveRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(), ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    public InscriptionsNouveauViewModel(
        IInscriptionRepository serviceInscriptions, IEleveRepository serviceEleves,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnneesScolaires)
    {
        _serviceInscriptions = serviceInscriptions;
        _serviceEleves = serviceEleves;
        _serviceClasses = serviceClasses;
        _serviceAnneesScolaires = serviceAnneesScolaires;
        _ = ChargerReferencesAsync();
    }

    private async Task ChargerReferencesAsync()
    {
        EstChargementReferences = true;

        if (!SessionUtilisateur.EstConnecte)
        {
            StatutFormulaire = "Vous devez être connecté pour inscrire un élève.";
            EstChargementReferences = false;
            return;
        }

        try
        {
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);
            ElevesDisponibles.Clear();
            foreach (var eleve in eleves) ElevesDisponibles.Add(eleve);
            AppliquerFiltreEleves();

            var classes = await _serviceClasses.ObtenirClassesAsync(CancellationToken.None);
            ClassesDisponibles.Clear();
            foreach (var classe in classes) ClassesDisponibles.Add(classe);

            var annees = await _serviceAnneesScolaires.ObtenirAnneesScolairesAsync(CancellationToken.None);
            AnneesDisponibles.Clear();
            foreach (var annee in annees) AnneesDisponibles.Add(annee);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = $"Impossible de charger les données de référence : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstChargementReferences = false;
        }
    }

    [RelayCommand]
    private async Task Creer()
    {
        EleveErreur = EleveSelectionne is null ? "L'élève est obligatoire." : null;
        ClasseErreur = ClasseSelectionnee is null ? "La classe est obligatoire." : null;
        AnneeErreur = AnneeSelectionnee is null ? "L'année scolaire est obligatoire." : null;

        if (EleveErreur is not null || ClasseErreur is not null || AnneeErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerInscriptionApiRequest(
                EleveSelectionne!.Id, AnneeSelectionnee!.Id, ClasseSelectionnee!.Id, (TypeInscriptionApi)TypeInscriptionIndex);
            await _serviceInscriptions.CreerInscriptionAsync(requete, CancellationToken.None);

            EleveSelectionne = null;
            ClasseSelectionnee = null;
            AnneeSelectionnee = null;
            TypeInscriptionIndex = 0;
            StatutFormulaire = "Inscription enregistrée avec succès.";
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}
