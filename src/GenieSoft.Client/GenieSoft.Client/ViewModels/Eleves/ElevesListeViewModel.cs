using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// Alimente ElevesListeView avec les élèves réels de l'établissement du
/// poste (GET /api/eleves via <see cref="ServiceEleves"/>) — fusion du
/// câblage Api réel avec les chips de filtre visuelles (eleves.html:104-105)
/// déjà construites : ces deux chips sont purement locales (aucune ligne de
/// démonstration ne filtrait réellement quoi que ce soit dessus non plus
/// avant ce câblage), donc rien ne justifiait de les retirer en même temps
/// que les données en dur. Recherche, tri de colonne, densité et pagination
/// restent VISUELS SEULEMENT : aucun endpoint ne les prend en charge encore
/// (voir backend/README.md — aucune liste n'est paginée). Le seul
/// comportement câblé de bout en bout, en plus du chargement, est la
/// sélection multiple -> barre de sélection groupée — et, maintenant, le
/// bouton "Nouvel élève" (<see cref="IDemandeNavigation"/>, même contrat
/// qu'AppShell.NavigationDemandee).
/// </summary>
public partial class ElevesListeViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly IEleveRepository _serviceEleves;
    private readonly IStatutEleveRepository _serviceStatutsEleves;

    public ObservableCollection<EleveLigne> Lignes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstPret))]
    [NotifyPropertyChangedFor(nameof(AErreur))]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Vrai quand le chargement est terminé et n'a pas échoué — condition d'affichage du tableau.</summary>
    public bool EstPret => !EstChargement && ErreurChargement is null;

    /// <summary>Vrai quand le chargement a échoué — condition d'affichage du message d'erreur.</summary>
    public bool AErreur => ErreurChargement is not null;

    /// <summary>Champ de recherche de la barre d'outils : lié pour que la
    /// saisie fonctionne comme un champ de texte ordinaire, mais ne filtre
    /// aucune ligne (aucun endpoint de recherche encore).</summary>
    [ObservableProperty]
    public partial string TermeRecherche { get; set; } = string.Empty;

    /// <summary>Chip "Cycle : Secondaire" (eleves.html:104). Purement locale
    /// et sans rapport avec l'Api : son retrait reste visuel, comme avant le
    /// câblage réel de la liste elle-même.</summary>
    [ObservableProperty]
    public partial bool FiltreCycleVisible { get; set; } = true;

    /// <summary>Chip "Statut : Actif" (eleves.html:105), même remarque.</summary>
    [ObservableProperty]
    public partial bool FiltreStatutVisible { get; set; } = true;

    /// <summary>Nombre de lignes actuellement cochées. Recalculé par
    /// <see cref="RecalculerSelection"/> à chaque changement de
    /// <see cref="EleveLigne.EstSelectionne"/> sur n'importe quelle ligne.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BarreSelectionVisible))]
    [NotifyPropertyChangedFor(nameof(TexteSelection))]
    public partial int NombreSelectionnes { get; set; }

    /// <summary>Visibilité de la barre de sélection groupée : apparaît dès qu'au moins une ligne est cochée.</summary>
    public bool BarreSelectionVisible => NombreSelectionnes > 0;

    public string TexteSelection => $"{NombreSelectionnes} élève(s) sélectionné(s)";

    [ObservableProperty]
    public partial string TexteEnTete { get; set; } = "Chargement…";

    [ObservableProperty]
    public partial string TexteToolbar { get; set; } = "…";

    [ObservableProperty]
    public partial string TexteAffichage { get; set; } = string.Empty;

    /// <summary>Case "tout sélectionner" de l'en-tête. Cochée seulement quand TOUTES les lignes le sont.</summary>
    public bool ToutSelectionne
    {
        get => Lignes.Count > 0 && Lignes.All(l => l.EstSelectionne);
        set
        {
            foreach (var ligne in Lignes) ligne.EstSelectionne = value;
        }
    }

    public ElevesListeViewModel() : this(new ServiceElevesLocal(), new ServiceStatutsElevesLocal())
    {
    }

    public ElevesListeViewModel(IEleveRepository serviceEleves, IStatutEleveRepository serviceStatutsEleves)
    {
        _serviceEleves = serviceEleves;
        _serviceStatutsEleves = serviceStatutsEleves;
        _ = ChargerElevesAsync();
    }

    private async Task ChargerElevesAsync()
    {
        EstChargement = true;
        ErreurChargement = null;

        if (!SessionUtilisateur.EstConnecte)
        {
            ErreurChargement = "Vous devez être connecté pour consulter la liste des élèves.";
            EstChargement = false;
            MettreAJourTextesCompteur();
            return;
        }

        try
        {
            var eleves = await _serviceEleves.ObtenirElevesAsync(CancellationToken.None);

            Lignes.Clear();
            foreach (var eleve in eleves)
            {
                var ligne = new EleveLigne(eleve.Id, eleve.Prenom, eleve.Nom, eleve.NumeroMatricule, eleve.Actif);
                ligne.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(EleveLigne.EstSelectionne)) RecalculerSelection();
                };
                Lignes.Add(ligne);
            }
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurChargement = ex.Message;
        }
        catch (DomainException ex)
        {
            ErreurChargement = ex.Message;
        }
        finally
        {
            EstChargement = false;
            MettreAJourTextesCompteur();
            OnPropertyChanged(nameof(ToutSelectionne));
        }
    }

    private void MettreAJourTextesCompteur()
    {
        var n = Lignes.Count;
        TexteEnTete = n switch
        {
            0 => "Aucun élève inscrit",
            1 => "1 élève inscrit",
            _ => $"{n} élèves inscrits",
        };
        TexteToolbar = $"{n} sur {n}";
        TexteAffichage = n == 0 ? "Aucun élève" : $"Affichage de 1 à {n} sur {n} élèves";
    }

    private void RecalculerSelection()
    {
        NombreSelectionnes = Lignes.Count(l => l.EstSelectionne);
        OnPropertyChanged(nameof(ToutSelectionne));
    }

    [RelayCommand]
    private void RetirerFiltreCycle() => FiltreCycleVisible = false;

    [RelayCommand]
    private void RetirerFiltreStatut() => FiltreStatutVisible = false;

    /// <summary>eleves.html:395, data-bulk-clear : décoche toutes les lignes,
    /// ce qui referme la barre par le même chemin que n'importe quel
    /// décochage individuel (RecalculerSelection, via l'abonnement du
    /// constructeur).</summary>
    [RelayCommand]
    private void AnnulerSelection()
    {
        foreach (var ligne in Lignes) ligne.EstSelectionne = false;
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void NaviguerVersNouvelEleve() => NavigationDemandee?.Invoke(this, "eleves-nouveau");

    [RelayCommand]
    private void NaviguerVersNouvelleInscription() => NavigationDemandee?.Invoke(this, "eleves-inscription");

    /// <summary>Archive un élève : demande confirmation (docs/superpowers/specs/
    /// 2026-09-18-modal-host-avalonia-design.md), puis appelle réellement
    /// POST /api/eleves/{id}/changer-statut vers le statut de code "INACTIF".
    /// Ces statuts sont des données de référence propres à chaque
    /// établissement — si aucun n'a ce code, l'action échoue avec un message
    /// explicite plutôt qu'une supposition silencieuse.</summary>
    [RelayCommand]
    private async Task ArchiverAsync(EleveLigne ligne)
    {
        await ServiceModal.Instance.ConfirmerAsync(
            "Archiver cet élève ?",
            // Reformulé (revue finale, Fix 6) : la formulation précédente
            // ("… peut être annulée plus tard depuis sa fiche") promettait un
            // chemin d'UI concret qui n'existe pas encore — ElevesFicheViewModel
            // n'a aujourd'hui AUCUNE commande câblée, donc aucun moyen réel
            // de réactiver un élève depuis cet écran. Le message ci-dessous
            // ne promet plus qu'un état ("restera consultable") et une
            // possibilité future ("pourra être réactivé plus tard"), sans
            // pointer vers un écran précis.
            $"{ligne.Nom} ({ligne.Matricule}) sera marqué comme inactif. Il restera consultable et pourra être réactivé plus tard.",
            async ct =>
            {
                var statuts = await _serviceStatutsEleves.ObtenirStatutsElevesAsync(ct);
                var statutInactif = statuts.FirstOrDefault(s => s.Code == "INACTIF");
                if (statutInactif is null)
                {
                    throw new AppelApiEchoueException(
                        "Aucun statut « Inactif » n'est configuré pour cet établissement — impossible d'archiver.");
                }

                await _serviceEleves.ChangerStatutAsync(ligne.Id, statutInactif.Id, ct);
                await ChargerElevesAsync();
            },
            texteConfirmer: "Archiver",
            destructif: true);
    }
}
