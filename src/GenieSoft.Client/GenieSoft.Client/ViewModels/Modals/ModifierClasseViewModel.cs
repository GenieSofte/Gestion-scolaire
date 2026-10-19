using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Classes;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier une classe" (2026-09-20, première modale à formulaire de
/// ce projet — jusqu'ici seule ConfirmationViewModel existait). Édite les
/// champs réellement mutables d'une classe (Nom, Cycle, Effectif maximum,
/// Salle habituelle, via PUT /api/classes/{id}) et, séparément, permet
/// d'assigner un titulaire (professeur principal + matière, via
/// POST /api/affectations-enseignants) — deux opérations Api distinctes,
/// envoyées l'une après l'autre à l'enregistrement si un professeur ET une
/// matière sont sélectionnés.
///
/// N'assigne un nouveau titulaire QUE si la sélection diffère de l'actuelle
/// (ClasseCarte.TitulaireEnseignantId/TitulaireMatiereId) : resoumettre la
/// même affectation créerait un doublon. Correctif du Point 7.3 de l'audit
/// (2026-10-19, bug « changer l'enseignant/la matière d'une classe n'est pas
/// pris en compte ») : changer de titulaire archive désormais explicitement
/// l'ANCIENNE affectation (ClasseCarte.TitulaireAffectationId, via
/// ArchiverAffectationEnseignantAsync) avant de créer la nouvelle — avant ce
/// correctif, l'ancienne n'était jamais désactivée et ClassesListeViewModel
/// retenait arbitrairement l'une ou l'autre des deux affectations
/// ProfesseurPrincipal=true désormais vraies pour la même classe.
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

    public IReadOnlyList<EnseignantApiDto> EnseignantsDisponibles { get; }
    public IReadOnlyList<MatiereApiDto> MatieresDisponibles { get; }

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
    public partial EnseignantApiDto? ProfPrincipalSelectionne { get; set; }

    [ObservableProperty]
    public partial MatiereApiDto? MatiereSelectionnee { get; set; }

    /// <summary>Obligatoire seulement si un professeur principal est
    /// sélectionné, jamais sinon — recalculée à chaque changement de l'un ou
    /// l'autre champ (2026-10-04), plus seulement au submit.</summary>
    [ObservableProperty]
    public partial string? MatiereErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnNomChanged(string value) => ValiderNom();
    partial void OnSalleHabituelleChanged(string value) => ValiderSalleHabituelle();
    partial void OnProfPrincipalSelectionneChanged(EnseignantApiDto? value) => ValiderMatiere();
    partial void OnMatiereSelectionneeChanged(MatiereApiDto? value) => ValiderMatiere();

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

    private void ValiderMatiere() =>
        MatiereErreur = ProfPrincipalSelectionne is not null && MatiereSelectionnee is null
            ? "La matière est obligatoire pour assigner un titulaire."
            : null;

    public ModifierClasseViewModel(
        ClasseCarte classe,
        IReadOnlyList<EnseignantApiDto> enseignantsDisponibles,
        IReadOnlyList<MatiereApiDto> matieresDisponibles,
        IClasseRepository serviceClasses,
        IAffectationEnseignantRepository serviceAffectations)
    {
        _classe = classe;
        _serviceClasses = serviceClasses;
        _serviceAffectations = serviceAffectations;

        EnseignantsDisponibles = enseignantsDisponibles.Where(e => e.Actif).ToList();
        // .Where(!EstSupprime) : depuis le Point 10.1 de l'audit (2026-10-19), une matière
        // archivée reste dans la liste transmise par ClassesListeViewModel/ClassesFicheViewModel
        // (nécessaire pour résoudre les noms des titulaires déjà affectés) — mais ne doit pas
        // être proposable comme NOUVEAU choix de titulaire ici, même patron que EnseignantsDisponibles.
        MatieresDisponibles = matieresDisponibles.Where(m => !m.EstSupprime).ToList();

        Nom = classe.Nom;
        CycleIndex = (int)classe.Cycle;
        EffectifMaximum = classe.Capacite;
        SalleHabituelle = classe.Salle ?? string.Empty;
        ProfPrincipalSelectionne = classe.TitulaireEnseignantId is { } idEnseignant
            ? EnseignantsDisponibles.FirstOrDefault(e => e.Id == idEnseignant)
            : null;
        MatiereSelectionnee = classe.TitulaireMatiereId is { } idMatiere
            ? MatieresDisponibles.FirstOrDefault(m => m.Id == idMatiere)
            : null;
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValiderNom();
        ValiderEffectifMaximum();
        ValiderSalleHabituelle();
        ValiderMatiere();

        if (NomErreur is not null || EffectifMaximumErreur is not null || SalleHabituelleErreur is not null || MatiereErreur is not null)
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

            if (ProfPrincipalSelectionne is not null && MatiereSelectionnee is not null
                && (ProfPrincipalSelectionne.Id != _classe.TitulaireEnseignantId || MatiereSelectionnee.Id != _classe.TitulaireMatiereId))
            {
                // Archiver l'ANCIENNE affectation avant d'en créer une nouvelle (Point 7.3 de
                // l'audit, 2026-10-19) : sans ce correctif, deux affectations ProfesseurPrincipal=true
                // coexistaient pour la même classe, et le rechargement de la liste retenait
                // arbitrairement l'une ou l'autre (voir le commentaire de tête, désormais corrigé).
                if (_classe.TitulaireAffectationId is { } ancienneAffectationId)
                {
                    await _serviceAffectations.ArchiverAffectationEnseignantAsync(ancienneAffectationId, CancellationToken.None);
                }

                await _serviceAffectations.CreerAffectationEnseignantAsync(
                    new CreerAffectationEnseignantApiRequest(
                        ProfPrincipalSelectionne.Id, _classe.Id, MatiereSelectionnee.Id, _classe.AnneeScolaireId,
                        Coefficient: null, HeuresParSemaine: null, ProfesseurPrincipal: true),
                    CancellationToken.None);
            }

            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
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

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }
}
