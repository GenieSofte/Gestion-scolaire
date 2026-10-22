using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier une classe" (2026-09-20, première modale à formulaire de
/// ce projet — jusqu'ici seule ConfirmationViewModel existait). Édite les
/// champs réellement mutables d'une classe (Nom, Cycle, Effectif maximum,
/// Salle habituelle, via PUT /api/classes/{id}) et, séparément, les « Matières
/// enseignées » : une ligne par matière avec son enseignant, dont un titulaire
/// (<see cref="Matieres"/>, Points 7.2 et 7.3 de l'audit, 2026-10-22).
///
/// Correctif de fond du Point 7.3 (bug « changer l'enseignant/la matière
/// d'une classe n'est pas pris en compte ») : la cause racine était qu'une
/// affectation ne se modifie pas et que l'ancienne n'était jamais archivée
/// (deux titulaires vrais pour la même classe, rechargement non
/// déterministe). <see cref="SelectionMatieresEnseignees.AppliquerAsync"/>
/// compare chaque ligne à l'affectation d'origine : inchangée, elle n'est pas
/// touchée ; décochée ou modifiée, elle est archivée puis remplacée ; il ne
/// reste jamais qu'un titulaire. Les deux opérations (classe, puis matières)
/// restent des appels distincts : si une matière échoue, la modale reste
/// ouverte avec la liste des matières à reprendre, et un nouvel essai ne
/// refait que ce qui a échoué.
///
/// Niveau de classe, année scolaire, type d'enseignement et filière ne sont
/// PAS éditables ici : attributs structurels, pas descriptifs — même
/// distinction que Classe.Modifier côté domaine.
///
/// Revue d'équipe du 2026-10-04 (RAPPORT.md §45, même rigueur que §44 sur
/// ClassesNouveauViewModel) :
/// - Validation vivante sur tous les champs (recalculée à chaque frappe, pas
///   seulement au clic sur "Enregistrer les modifications"), bornes alignées
///   sur ModifierClasseValidator (serveur) : Nom/Salle ≤100.
/// - "Effectif maximum" arrondi à l'entier dès la saisie (évite une
///   troncature silencieuse au submit), borné à [1, 500] — même borne haute
///   que ClassesNouveauViewModel, pour une cohérence totale entre création et
///   modification d'une classe.
/// - Formulaire entier verrouillé pendant l'envoi (EstEnCours), pas seulement
///   le bouton "Enregistrer".
/// - Message d'échec contextualisé : "Impossible de modifier {Nom} :
///   {raison}" au lieu du texte brut de l'exception seul.
/// </summary>
public sealed partial class ModifierClasseViewModel : ModalViewModelBase<bool>
{
    private readonly ClasseCarte _classe;
    private readonly IClasseRepository _serviceClasses;
    private readonly IAffectationEnseignantRepository _serviceAffectations;

    private readonly IReadOnlyList<AffectationEnseignantApiDto> _affectationsDeLaClasse;
    private bool _classeModifiee;

    /// <summary>« Matières enseignées » : une ligne par matière avec son enseignant, et le titulaire
    /// choisi parmi elles.</summary>
    public SelectionMatieresEnseignees Matieres { get; } = new();

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    /// <summary>Index sélectionné du ComboBox Cycle — même correspondance
    /// directe à CycleApi que ClassesNouveauViewModel.CycleIndex.</summary>
    [ObservableProperty]
    public partial int CycleIndex { get; set; }

    /// <summary>Bornée à [1, 500] depuis le 2026-10-04 — arrondie à l'entier
    /// dès la saisie par <see cref="OnEffectifMaximumChanged"/>, jamais
    /// seulement au submit — même règle que ClassesNouveauViewModel.</summary>
    [ObservableProperty]
    public partial decimal? EffectifMaximum { get; set; }

    [ObservableProperty]
    public partial string? EffectifMaximumErreur { get; set; }

    [ObservableProperty]
    public partial string SalleHabituelle { get; set; }

    [ObservableProperty]
    public partial string? SalleHabituelleErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnNomChanged(string value) => ValiderNom();
    partial void OnSalleHabituelleChanged(string value) => ValiderSalleHabituelle();

    /// <summary>Arrondit systématiquement à l'entier le plus proche avant de
    /// valider — une troncature silencieuse au submit (ancien comportement,
    /// "(int)EffectifMaximum.Value") aurait accepté une valeur décimale sans
    /// jamais le signaler. La ré-affectation ci-dessous redéclenche ce même
    /// gestionnaire une seconde fois avec une valeur déjà entière, qui ne
    /// boucle donc pas davantage — même patron que ClassesNouveauViewModel.</summary>
    partial void OnEffectifMaximumChanged(decimal? value)
    {
        if (value is { } v && v != Math.Round(v))
        {
            EffectifMaximum = Math.Round(v, MidpointRounding.AwayFromZero);
            return;
        }

        ValiderEffectifMaximum();
    }

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la classe est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom de la classe ne doit pas dépasser 100 caractères."
            : null;

    private void ValiderSalleHabituelle() =>
        SalleHabituelleErreur = SalleHabituelle.Trim().Length > 100 ? "La salle habituelle ne doit pas dépasser 100 caractères." : null;

    private void ValiderEffectifMaximum() =>
        EffectifMaximumErreur = EffectifMaximum is null ? "L'effectif maximum est obligatoire."
            : EffectifMaximum.Value is < 1 or > 500 ? "L'effectif maximum doit être compris entre 1 et 500."
            : null;

    public ModifierClasseViewModel(
        ClasseCarte classe,
        IReadOnlyList<EnseignantApiDto> enseignantsDisponibles,
        IReadOnlyList<MatiereApiDto> matieresDisponibles,
        IReadOnlyList<AffectationEnseignantApiDto> affectationsDeLaClasse,
        IClasseRepository serviceClasses,
        IAffectationEnseignantRepository serviceAffectations)
    {
        _classe = classe;
        _serviceClasses = serviceClasses;
        _serviceAffectations = serviceAffectations;
        _affectationsDeLaClasse = affectationsDeLaClasse.Where(a => a.ClasseId == classe.Id).ToList();

        // SelectionMatieresEnseignees écarte les matières archivées (Point 10.1 : elles restent dans la
        // liste transmise pour résoudre les noms des titulaires déjà affectés, mais ne se proposent pas
        // comme nouveau choix) et ne propose que les enseignants actifs — plus l'enseignant déjà affecté
        // à la classe même s'il est devenu inactif, pour ne pas perdre son affectation.
        Matieres.Charger(matieresDisponibles, enseignantsDisponibles, _affectationsDeLaClasse);

        Nom = classe.Nom;
        CycleIndex = (int)classe.Cycle;
        EffectifMaximum = classe.Capacite;
        SalleHabituelle = classe.Salle ?? string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValiderNom();
        ValiderEffectifMaximum();
        ValiderSalleHabituelle();
        var matieresValides = Matieres.Valider();

        if (NomErreur is not null || EffectifMaximumErreur is not null || SalleHabituelleErreur is not null || !matieresValides)
        {
            return;
        }

        var nom = Nom;
        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceClasses.ModifierClasseAsync(
                _classe.Id,
                new ModifierClasseApiRequest(Nom, (CycleApi)CycleIndex, (int)EffectifMaximum!.Value,
                    string.IsNullOrWhiteSpace(SalleHabituelle) ? null : SalleHabituelle),
                CancellationToken.None);
            _classeModifiee = true;

            var echecs = await Matieres.AppliquerAsync(
                _serviceAffectations, _classe.Id, _classe.AnneeScolaireId, _affectationsDeLaClasse, CancellationToken.None);
            if (echecs.Count > 0)
            {
                MessageErreur = $"{nom} a été modifiée, mais certaines matières n'ont pas pu être enregistrées : {SelectionMatieresEnseignees.ResumerEchecs(echecs)}";
                return;
            }

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = $"Impossible de modifier {nom} : {ex.Message}";
        }
        catch (DomainException ex)
        {
            MessageErreur = $"Impossible de modifier {nom} : {ex.Message}";
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            MessageErreur = $"Impossible de modifier {nom} : {TraducteurErreurs.VersMessageHumain(ex)}";
        }
        finally
        {
            EstEnCours = false;
        }
    }

    /// <summary>Ferme sans enregistrer — sauf si la classe a déjà été modifiée par un enregistrement
    /// partiel (une matière en échec) : l'appelant doit alors recharger ses données.</summary>
    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(_classeModifiee);
    }
}
