using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale de création/modification d'un créneau d'emploi du temps (module
/// Emploi du temps, 2026-09-21, recommandation UX/UI validée) — POST/PUT
/// /api/creneaux-edt existaient déjà côté Api sans appelant client (voir
/// ICreneauEdtRepository). Un seul ViewModel pour les deux modes : la classe
/// est éditable à la création (ComboBox) mais fixe à la modification
/// (CreneauEdt.Modifier() côté domaine ne prend d'ailleurs pas ClasseId en
/// paramètre — attribut structurel, pas descriptif, même convention que
/// Classe.Cycle/TypeFiliereId ailleurs dans ce projet).
///
/// Détection de conflit : purement informative, jamais bloquante — rien côté
/// serveur n'empêche aujourd'hui deux créneaux de partager un enseignant ou
/// une salle au même moment, donc bloquer seulement ici donnerait une
/// fausse garantie. Recalculée en continu (OnXChanged) à partir de
/// l'instantané de créneaux transmis par l'écran appelant à l'ouverture —
/// pas d'appel réseau supplémentaire pour une simple vérification locale.
/// </summary>
public sealed partial class CreneauEdtViewModel : ModalViewModelBase<bool>
{
    private static readonly string[] LibellesJours = ["Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi"];

    private static readonly IReadOnlyList<CreneauHoraireOption> HorairesDisponibles = ConstruireHoraires();

    private readonly ICreneauEdtRepository _serviceCreneaux;
    private readonly IMatiereRepository _serviceMatieres;
    private readonly IEnseignantRepository _serviceEnseignants;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAnneeScolaireRepository _serviceAnnees;

    private readonly IReadOnlyList<CreneauEdtApiDto> _creneauxExistants;
    private readonly CreneauEdtApiDto? _creneauAModifier;
    private readonly Guid? _classeIdPreselectionnee;
    private readonly Guid? _enseignantIdPreselectionne;
    private Guid _anneeScolaireActiveId;

    public bool EstCreation { get; }
    public string Titre => EstCreation ? "Nouveau créneau" : "Modifier le créneau";

    /// <summary>Nom de la classe affiché en lecture seule à la modification
    /// (voir le commentaire de tête : la classe n'est pas modifiable une
    /// fois le créneau créé).</summary>
    public string? ClasseNomAffiche { get; }

    public ObservableCollection<SujetEdtOption> ClassesDisponibles { get; } = [];
    public ObservableCollection<SujetEdtOption> MatieresDisponibles { get; } = [];
    public ObservableCollection<SujetEdtOption> EnseignantsDisponibles { get; } = [];
    public IReadOnlyList<string> JoursDisponibles => LibellesJours;
    public IReadOnlyList<CreneauHoraireOption> Horaires => HorairesDisponibles;

    [ObservableProperty]
    public partial SujetEdtOption? ClasseSelectionnee { get; set; }

    [ObservableProperty]
    public partial SujetEdtOption? MatiereSelectionnee { get; set; }

    [ObservableProperty]
    public partial SujetEdtOption? EnseignantSelectionne { get; set; }

    [ObservableProperty]
    public partial int JourIndex { get; set; }

    [ObservableProperty]
    public partial CreneauHoraireOption? HeureDebutSelectionnee { get; set; }

    [ObservableProperty]
    public partial CreneauHoraireOption? HeureFinSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? Salle { get; set; }

    [ObservableProperty]
    public partial bool EstChargement { get; set; } = true;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    [ObservableProperty]
    public partial string? MessageConflit { get; set; }

    /// <summary>Construit la modale en mode CRÉATION avec les services réels
    /// de l'application. L'une des deux présélections (classe ou enseignant)
    /// vient du contexte d'où l'écran a été ouvert (vue "Par classe" ou "Par
    /// enseignant") — jamais les deux à la fois.</summary>
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne)
        : this(creneauxExistants, classePreselectionnee, enseignantPreselectionne,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    /// <summary>Construit la modale en mode CRÉATION avec des repositories
    /// injectés — même convention que les autres ViewModels de ce projet
    /// (EmploiDuTempsViewModel, ModifierPeriodeNotationViewModel, etc.) :
    /// permet de tester ce ViewModel avec des fakes sans appel réseau.</summary>
    public CreneauEdtViewModel(
        IReadOnlyList<CreneauEdtApiDto> creneauxExistants, SujetEdtOption? classePreselectionnee, SujetEdtOption? enseignantPreselectionne,
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees)
        : this(serviceCreneaux, serviceMatieres, serviceEnseignants, serviceClasses, serviceAnnees)
    {
        EstCreation = true;
        _creneauxExistants = creneauxExistants;
        _classeIdPreselectionnee = classePreselectionnee?.Id;
        _enseignantIdPreselectionne = enseignantPreselectionne?.Id;
        JourIndex = 0;
        HeureDebutSelectionnee = HorairesDisponibles.First(h => h.Valeur == TimeSpan.FromHours(8));
        HeureFinSelectionnee = HorairesDisponibles.First(h => h.Valeur == TimeSpan.FromHours(9));

        _ = ChargerAsync();
    }

    /// <summary>Construit la modale en mode MODIFICATION avec les services
    /// réels de l'application.</summary>
    public CreneauEdtViewModel(IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche)
        : this(creneauxExistants, creneauAModifier, classeNomAffiche,
            ConteneurApplication.Fournisseur.GetRequiredService<ICreneauEdtRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IEnseignantRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IClasseRepository>(),
            ConteneurApplication.Fournisseur.GetRequiredService<IAnneeScolaireRepository>())
    {
    }

    /// <summary>Construit la modale en mode MODIFICATION avec des
    /// repositories injectés — voir le commentaire du constructeur de
    /// création équivalent.</summary>
    public CreneauEdtViewModel(
        IReadOnlyList<CreneauEdtApiDto> creneauxExistants, CreneauEdtApiDto creneauAModifier, string classeNomAffiche,
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees)
        : this(serviceCreneaux, serviceMatieres, serviceEnseignants, serviceClasses, serviceAnnees)
    {
        EstCreation = false;
        _creneauxExistants = creneauxExistants;
        _creneauAModifier = creneauAModifier;
        ClasseNomAffiche = classeNomAffiche;

        _ = ChargerAsync();
    }

    private CreneauEdtViewModel(
        ICreneauEdtRepository serviceCreneaux, IMatiereRepository serviceMatieres, IEnseignantRepository serviceEnseignants,
        IClasseRepository serviceClasses, IAnneeScolaireRepository serviceAnnees)
    {
        _serviceCreneaux = serviceCreneaux;
        _serviceMatieres = serviceMatieres;
        _serviceEnseignants = serviceEnseignants;
        _serviceClasses = serviceClasses;
        _serviceAnnees = serviceAnnees;
        _creneauxExistants = [];
    }

    private static IReadOnlyList<CreneauHoraireOption> ConstruireHoraires()
    {
        var horaires = new List<CreneauHoraireOption>();
        for (var minutes = 6 * 60; minutes <= 20 * 60; minutes += 30)
        {
            var valeur = TimeSpan.FromMinutes(minutes);
            horaires.Add(new CreneauHoraireOption(valeur, valeur.Minutes == 0 ? $"{valeur.Hours}h00" : $"{valeur.Hours}h30"));
        }
        return horaires;
    }

    private async Task ChargerAsync()
    {
        EstChargement = true;
        MessageErreur = null;

        try
        {
            var ct = CancellationToken.None;
            var tacheClasses = _serviceClasses.ObtenirClassesAsync(ct);
            var tacheMatieres = _serviceMatieres.ObtenirMatieresAsync(ct);
            var tacheEnseignants = _serviceEnseignants.ObtenirEnseignantsAsync(ct);
            var tacheAnnees = _serviceAnnees.ObtenirAnneesScolairesAsync(ct);
            await Task.WhenAll(tacheClasses, tacheMatieres, tacheEnseignants, tacheAnnees);

            ClassesDisponibles.Clear();
            foreach (var classe in tacheClasses.Result.OrderBy(c => c.Nom))
                ClassesDisponibles.Add(new SujetEdtOption(classe.Id, classe.Nom));

            MatieresDisponibles.Clear();
            foreach (var matiere in tacheMatieres.Result.OrderBy(m => m.Nom))
                MatieresDisponibles.Add(new SujetEdtOption(matiere.Id, matiere.Nom));

            EnseignantsDisponibles.Clear();
            foreach (var enseignant in tacheEnseignants.Result.Where(e => e.Actif).OrderBy(e => e.Nom))
                EnseignantsDisponibles.Add(new SujetEdtOption(enseignant.Id, $"{enseignant.Prenom} {enseignant.Nom}"));

            _anneeScolaireActiveId = tacheAnnees.Result.OrderByDescending(a => a.DateDebut).FirstOrDefault()?.Id ?? Guid.Empty;

            if (EstCreation)
            {
                ClasseSelectionnee = _classeIdPreselectionnee is { } classeId ? ClassesDisponibles.FirstOrDefault(o => o.Id == classeId) : null;
                EnseignantSelectionne = _enseignantIdPreselectionne is { } enseignantId ? EnseignantsDisponibles.FirstOrDefault(o => o.Id == enseignantId) : null;
            }
            else if (_creneauAModifier is { } creneau)
            {
                ClasseSelectionnee = ClassesDisponibles.FirstOrDefault(o => o.Id == creneau.ClasseId);
                MatiereSelectionnee = MatieresDisponibles.FirstOrDefault(o => o.Id == creneau.MatiereId);
                EnseignantSelectionne = EnseignantsDisponibles.FirstOrDefault(o => o.Id == creneau.EnseignantId);
                JourIndex = creneau.JourSemaine - 1;
                HeureDebutSelectionnee = HorairesDisponibles.FirstOrDefault(h => h.Valeur == creneau.HeureDebut);
                HeureFinSelectionnee = HorairesDisponibles.FirstOrDefault(h => h.Valeur == creneau.HeureFin);
                Salle = creneau.Salle;
            }

            RecalculerConflit();
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstChargement = false;
        }
    }

    partial void OnJourIndexChanged(int value) => RecalculerConflit();
    partial void OnHeureDebutSelectionneeChanged(CreneauHoraireOption? value) => RecalculerConflit();
    partial void OnHeureFinSelectionneeChanged(CreneauHoraireOption? value) => RecalculerConflit();
    partial void OnEnseignantSelectionneChanged(SujetEdtOption? value) => RecalculerConflit();
    partial void OnSalleChanged(string? value) => RecalculerConflit();

    private void RecalculerConflit()
    {
        if (EnseignantSelectionne is null || HeureDebutSelectionnee is null || HeureFinSelectionnee is null)
        {
            MessageConflit = null;
            return;
        }

        var jour = JourIndex + 1;
        var debut = HeureDebutSelectionnee.Valeur;
        var fin = HeureFinSelectionnee.Valeur;
        var salle = Salle;

        var conflit = _creneauxExistants.FirstOrDefault(c =>
            c.Id != _creneauAModifier?.Id &&
            c.JourSemaine == jour &&
            c.HeureDebut < fin && debut < c.HeureFin &&
            (c.EnseignantId == EnseignantSelectionne.Id ||
             (!string.IsNullOrWhiteSpace(salle) && string.Equals(c.Salle, salle, StringComparison.OrdinalIgnoreCase))));

        if (conflit is null)
        {
            MessageConflit = null;
            return;
        }

        var plage = $"{conflit.HeureDebut:hh\\hmm} – {conflit.HeureFin:hh\\hmm}";
        MessageConflit = conflit.EnseignantId == EnseignantSelectionne.Id
            ? $"Cet enseignant a déjà un cours {LibellesJours[jour - 1]} de {plage}."
            : $"La salle « {salle} » est déjà occupée {LibellesJours[jour - 1]} de {plage}.";
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        MessageErreur = null;

        if (ClasseSelectionnee is null || MatiereSelectionnee is null || EnseignantSelectionne is null ||
            HeureDebutSelectionnee is null || HeureFinSelectionnee is null)
        {
            MessageErreur = "Sélectionnez une classe, une matière, un enseignant et un horaire.";
            return;
        }

        if (HeureFinSelectionnee.Valeur <= HeureDebutSelectionnee.Valeur)
        {
            MessageErreur = "L'heure de fin doit être postérieure à l'heure de début.";
            return;
        }

        EstEnCours = true;
        try
        {
            var ct = CancellationToken.None;
            var jour = JourIndex + 1;
            var salle = string.IsNullOrWhiteSpace(Salle) ? null : Salle;

            if (EstCreation)
            {
                await _serviceCreneaux.CreerCreneauAsync(new CreerCreneauApiRequest(
                    ClasseSelectionnee.Id, MatiereSelectionnee.Id, EnseignantSelectionne.Id, _anneeScolaireActiveId,
                    jour, HeureDebutSelectionnee.Valeur, HeureFinSelectionnee.Valeur, salle), ct);
            }
            else
            {
                await _serviceCreneaux.ModifierCreneauAsync(_creneauAModifier!.Id, new ModifierCreneauApiRequest(
                    MatiereSelectionnee.Id, EnseignantSelectionne.Id, jour, HeureDebutSelectionnee.Valeur, HeureFinSelectionnee.Valeur, salle), ct);
            }

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCours = false;
        }
    }

    [RelayCommand]
    private void Annuler() => Fermer(false);
}
