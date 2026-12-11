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

namespace GenieSoft.Client.ViewModels.Parametres;

/// <summary>
/// Carte « Décisions définitives » de l'onglet Identité (RAPPORT.md §93) : numéro d'agrément, cycles proposés et
/// types d'enseignement actifs. Extraite de <see cref="ParametresGeneralViewModel"/> parce que ces trois décisions
/// n'obéissent PAS à la logique « modifier puis Enregistrer » du reste de l'onglet : chacune est irréversible et
/// passe par l'assistant d'activation (<see cref="ActivationDefinitiveViewModel"/>), jamais par un simple clic.
///
/// Cette carte ne décide rien elle-même : elle montre l'état réel (lu dans la base locale), indique si
/// l'utilisateur a le droit d'agir, et ouvre l'assistant. Elle relit tout à la fermeture de celui-ci, donc ce
/// qu'elle affiche est toujours l'état enregistré, jamais une supposition.
/// </summary>
public sealed partial class ParametresStructureViewModel : ViewModelBase
{
    private readonly IEtablissementRepository _etablissement;
    private readonly IEtablissementTypeEnseignementRepository _types;
    private readonly IEtablissementCycleActifRepository _cycles;
    private readonly IServiceReverificationMotDePasse _reverification;
    private readonly IServiceModal _modal;

    public ParametresStructureViewModel(
        IEtablissementRepository etablissement, IEtablissementTypeEnseignementRepository types,
        IEtablissementCycleActifRepository cycles, IServiceReverificationMotDePasse reverification, IServiceModal? modal = null)
    {
        _etablissement = etablissement;
        _types = types;
        _cycles = cycles;
        _reverification = reverification;
        _modal = modal ?? ServiceModal.Instance;

        Agrement = new DecisionDefinitive(CategorieDecision.NumeroAgrement, "Numéro d'agrément",
            "Référence officielle de l'établissement, imprimée sur les bulletins, cartes scolaires et documents officiels.",
            "Il figurera sur tous les documents officiels. Il ne pourra plus être modifié, ni par vous ni par un autre utilisateur : relisez-le attentivement.");

        Cycles =
        [
            CreerCycle(CycleApi.Prescolaire, "Jardin d'enfants"),
            CreerCycle(CycleApi.Primaire, "Primaire"),
            CreerCycle(CycleApi.College, "Collège"),
            CreerCycle(CycleApi.Lycee, "Lycée"),
        ];

        Types =
        [
            CreerType(TypeEnseignementApi.General, "Général"),
            CreerType(TypeEnseignementApi.Professionnel, "Professionnel"),
        ];

        _ = ChargerAsync();
    }

    private static DecisionDefinitive CreerCycle(CycleApi cycle, string libelle) => new(
        CategorieDecision.Cycle, libelle,
        "Détermine le référentiel des niveaux configurables (onglet Académique) et les cycles proposés à la création d'une classe.",
        "Ce cycle sera proposé à la création des classes et dans la configuration des niveaux (onglet Académique). Il ne pourra plus être désactivé, ni par vous ni par un autre utilisateur.",
        cycle: cycle);

    private static DecisionDefinitive CreerType(TypeEnseignementApi type, string libelle) => new(
        CategorieDecision.TypeEnseignement, libelle,
        type == TypeEnseignementApi.Professionnel
            ? "Filières, stages et bulletin de formation professionnelle. L'école ne pourra pas être aussi générale."
            : "Collège et lycée, bulletins avec rang. L'école ne pourra pas être aussi professionnelle.",
        "Une école est soit générale, soit professionnelle, jamais les deux. Ce choix est définitif : l'application n'affichera plus que ce qui concerne ce type d'enseignement.",
        typeEnseignement: type);

    public DecisionDefinitive Agrement { get; }

    public ObservableCollection<DecisionDefinitive> Cycles { get; }

    public ObservableCollection<DecisionDefinitive> Types { get; }

    // Travail 8 : une fois un type choisi, l'autre n'est plus une décision à prendre.
    private IEnumerable<DecisionDefinitive> Toutes => new[] { Agrement }.Concat(Cycles).Concat(Types.Any(t => t.EstDefinie) ? [] : Types);

    /// <summary>Travail 8f : école configurée avec les deux types (erreur d'avant la règle). La carte demande d'en garder un.</summary>
    [ObservableProperty]
    public partial bool DeuxTypesActifs { get; set; }

    // ---------- Chargement ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutDefinir), nameof(AAfficherAide))]
    public partial bool EstEnChargement { get; set; }

    /// <summary>Vrai si l'état réel n'a pas pu être lu : la carte n'affiche alors AUCUN état supposé et interdit d'agir.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeutDefinir), nameof(AAfficherAide))]
    public partial bool ChargementEchoue { get; set; }

    [ObservableProperty]
    public partial string? ErreurChargement { get; set; }

    /// <summary>Vrai si le type d'enseignement « Professionnel » est actif. Lu par l'onglet Académique pour n'afficher la
    /// carte « Filières professionnelles » que si elle a un sens (ce rôle était tenu par ParametresGeneralViewModel).</summary>
    [ObservableProperty]
    public partial bool TypeProfessionnelActif { get; set; }

    /// <summary>Relit l'état réel depuis la base locale. Appelée à l'ouverture, au « Réessayer » et à la fermeture de l'assistant.</summary>
    public async Task ChargerAsync()
    {
        EstEnChargement = true;
        ChargementEchoue = false;
        ErreurChargement = null;
        try
        {
            var etablissement = await _etablissement.ObtenirEtablissementAsync(CancellationToken.None);
            var cyclesActifs = await _cycles.ObtenirCyclesActifsAsync(CancellationToken.None);
            var typesActifs = await _types.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);

            var numero = etablissement.NumeroAgrement;
            Agrement.EstDefinie = !string.IsNullOrWhiteSpace(numero);
            Agrement.EtatTexte = Agrement.EstDefinie ? $"{numero} — défini, ne peut plus être modifié" : "Non défini";

            foreach (var cycle in Cycles)
            {
                var actif = cyclesActifs.FirstOrDefault(c => c.Cycle == cycle.Cycle);
                cycle.EstDefinie = actif is not null;
                cycle.EtatTexte = EtatActivation(actif?.DateActivation, actif is not null);
            }

            foreach (var type in Types)
            {
                var actif = typesActifs.FirstOrDefault(t => t.TypeEnseignement == type.TypeEnseignement);
                type.EstDefinie = actif is not null;
                type.EtatTexte = EtatActivation(actif?.DateActivation, actif is not null);
            }

            TypeProfessionnelActif = Types.Any(t => t.TypeEnseignement == TypeEnseignementApi.Professionnel && t.EstDefinie);
            var nombreDefinis = Types.Count(t => t.EstDefinie);
            DeuxTypesActifs = nombreDefinis > 1;
            foreach (var type in Types) type.EstMasquee = nombreDefinis == 1 && !type.EstDefinie;
            ProfilEnseignement.Oublier();
        }
        catch (Exception ex)
        {
            ChargementEchoue = true;
            ErreurChargement = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnChargement = false;
            NotifierEtat();
        }
    }

    private static string EtatActivation(DateTime? date, bool actif) =>
        !actif ? "Non activé" : date is { } d ? $"Activé le {d.ToLocalTime():dd/MM/yyyy}" : "Activé";

    [RelayCommand]
    private Task ReessayerAsync() => ChargerAsync();

    // ---------- Droits ----------

    /// <summary>Vrai si l'utilisateur peut prendre ces décisions. Sinon la carte reste consultable en lecture seule :
    /// mieux vaut expliquer « réservé à l'administrateur » que proposer un bouton qui échouerait.</summary>
    public bool EstAutorise =>
        GardeDroits.Autorise(CodesPermission.EtablissementModifier)
        && GardeDroits.Autorise(CodesPermission.EtablissementCycleCreer)
        && GardeDroits.Autorise(CodesPermission.EtablissementTypeEnseignementCreer);

    public bool EstEnLectureSeule => !EstAutorise;

    // ---------- État dérivé ----------

    /// <summary>Vrai si au moins une décision reste à prendre.</summary>
    public bool AEncoreADefinir => Toutes.Any(d => !d.EstDefinie);

    /// <summary>Vrai si le bouton « Définir… » peut agir : droits, état lu avec succès, quelque chose à définir.</summary>
    public bool PeutDefinir => EstAutorise && !EstEnChargement && !ChargementEchoue && AEncoreADefinir;

    /// <summary>Vrai si l'établissement n'a encore choisi aucun cycle ni aucun type d'enseignement (première
    /// configuration) : la carte l'explique et met l'action en avant.</summary>
    public bool AucuneStructureDefinie => !EstEnChargement && !ChargementEchoue
        && !Cycles.Any(c => c.EstDefinie) && !Types.Any(t => t.EstDefinie);

    /// <summary>Vrai si l'on peut afficher l'état des décisions (chargement terminé et réussi).</summary>
    public bool AAfficherAide => !EstEnChargement && !ChargementEchoue;

    private void NotifierEtat()
    {
        OnPropertyChanged(nameof(AEncoreADefinir));
        OnPropertyChanged(nameof(PeutDefinir));
        OnPropertyChanged(nameof(AucuneStructureDefinie));
        OnPropertyChanged(nameof(AAfficherAide));
        OnPropertyChanged(nameof(EstAutorise));
        OnPropertyChanged(nameof(EstEnLectureSeule));
    }

    // ---------- Messages de la carte ----------

    [ObservableProperty]
    public partial string? MessageSucces { get; set; }
    partial void OnMessageSuccesChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Succes(value); }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }
    partial void OnMessageErreurChanged(string? value) { if (value is not null) ServiceNotifications.Instance.Echec(value); }

    // ---------- Assistant ----------

    /// <summary>Ouvre l'assistant sur les décisions encore à prendre. <paramref name="preselection"/> (le bouton
    /// « Activer… » d'une ligne) coche d'emblée cette décision ; sans paramètre, rien n'est coché.</summary>
    [RelayCommand]
    private async Task OuvrirAssistantAsync(DecisionDefinitive? preselection)
    {
        MessageSucces = null;
        MessageErreur = null;

        if (!EstAutorise)
        {
            MessageErreur = "Seul un administrateur peut prendre ces décisions. Demandez-lui de le faire.";
            return;
        }

        var disponibles = Toutes.Where(d => !d.EstDefinie).ToList();
        if (disponibles.Count == 0)
        {
            return;
        }

        var assistant = new ActivationDefinitiveViewModel(disponibles, preselection, _etablissement, _cycles, _types, _reverification);

        ResultatActivationDefinitive? bilan;
        try
        {
            bilan = await _modal.OuvrirAsync(assistant);
        }
        catch (InvalidOperationException)
        {
            // Une autre modale est déjà ouverte : rien à faire, l'utilisateur la voit.
            return;
        }

        if (bilan is null)
        {
            return;
        }

        await ChargerAsync();

        if (bilan.NombreEchecs == 0 && bilan.NombreReussies > 0)
        {
            MessageSucces = bilan.NombreReussies == 1
                ? "La décision a été enregistrée. Elle est définitive."
                : $"Les {bilan.NombreReussies} décisions ont été enregistrées. Elles sont définitives.";
        }
        else if (bilan.NombreEchecs > 0)
        {
            MessageErreur = bilan.NombreReussies == 0
                ? "Aucune décision n'a pu être enregistrée. Rien n'a été modifié. Vous pouvez réessayer."
                : $"{bilan.NombreReussies} décision(s) enregistrée(s), {bilan.NombreEchecs} en échec. Les décisions en échec n'ont rien modifié : vous pouvez les reprendre.";
        }
    }

    // ---------- Travail 8f : garder un seul type ----------

    [RelayCommand]
    private Task GarderGeneralAsync() => GarderSeulAsync(TypeEnseignementApi.General);

    [RelayCommand]
    private Task GarderProfessionnelAsync() => GarderSeulAsync(TypeEnseignementApi.Professionnel);

    private async Task GarderSeulAsync(TypeEnseignementApi garde)
    {
        MessageSucces = null;
        MessageErreur = null;
        if (!EstAutorise)
        {
            MessageErreur = "Seul un administrateur peut choisir le type d'enseignement de l'école. Demandez-lui de le faire.";
            return;
        }

        var nom = garde == TypeEnseignementApi.Professionnel ? "professionnel" : "général";
        var autre = garde == TypeEnseignementApi.Professionnel ? "général" : "professionnel";
        var confirmation = new ConfirmationViewModel(
            $"Garder l'enseignement {nom} ?",
            $"L'école sera configurée en enseignement {nom}, définitivement. Ce qui ne concerne que l'enseignement {autre} sera masqué. "
            + "Aucune donnée n'est supprimée : les classes existantes restent visibles.",
            ct => _types.ConserverSeulAsync(garde, ct), $"Garder l'enseignement {nom}", "Annuler", destructif: true);
        bool? confirme;
        try
        {
            confirme = await _modal.OuvrirAsync(confirmation);
        }
        catch (InvalidOperationException)
        {
            return;
        }
        catch (Exception ex)
        {
            MessageErreur = "Le type d'enseignement n'a pas pu être enregistré. Rien n'a changé : " + TraducteurErreurs.VersMessageHumain(ex);
            return;
        }

        if (confirme != true) return;
        await ChargerAsync();
        MessageSucces = $"Votre école est maintenant configurée en enseignement {nom}.";
    }
}
