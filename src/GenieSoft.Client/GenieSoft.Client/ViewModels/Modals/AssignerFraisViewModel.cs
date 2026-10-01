using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Assigner des frais" (2026-09-20) — crée un échéancier réel
/// (POST /api/echeanciers) pour un élève, avec création à la volée du type
/// de frais et/ou de la période de frais si aucun n'existe encore (une
/// installation neuve n'en a par défaut aucun, la gestion complète — modifier,
/// archiver — restant en Phase 2/Paramètres financiers). Sans ce petit
/// formulaire inline, "Enregistrer un paiement" serait une impasse tant que
/// personne n'a créé la moindre référence.
/// </summary>
public sealed partial class AssignerFraisViewModel : ModalViewModelBase<bool>
{
    private readonly bool _eleveVerrouille;
    private readonly IReadOnlyList<InscriptionApiDto> _inscriptions;
    private readonly ITypeFraisRepository _serviceTypesFrais;
    private readonly IPeriodeFraisRepository _servicePeriodesFrais;
    private readonly IEcheancierRepository _serviceEcheanciers;

    public IReadOnlyList<EleveApiDto> ElevesDisponibles { get; }

    [ObservableProperty]
    public partial EleveApiDto? EleveSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurEleve { get; set; }

    /// <summary>Non bloquant (contrairement à <see cref="ErreurEleve"/>) :
    /// signale qu'assigner des frais à cet élève est possible mais inhabituel
    /// — aucune inscription n'existe pour lui, dans aucune classe ni année.
    /// Un échéancier reste légitime sans inscription (acompte de
    /// préinscription, solde d'une année précédente) : on avertit plutôt que
    /// bloquer.</summary>
    [ObservableProperty]
    public partial string? AvertissementEleveNonInscrit { get; set; }

    partial void OnEleveSelectionneChanged(EleveApiDto? value) =>
        AvertissementEleveNonInscrit = value is not null && !_inscriptions.Any(i => i.EleveId == value.Id)
            ? "Cet élève n'a aucune inscription enregistrée — vérifiez qu'il s'agit bien de l'élève concerné avant de continuer."
            : null;

    public bool EleveModifiable => !_eleveVerrouille;

    public ObservableCollection<TypeFraisApiDto> TypesDisponibles { get; }

    [ObservableProperty]
    public partial TypeFraisApiDto? TypeSelectionne { get; set; }

    [ObservableProperty]
    public partial string? ErreurType { get; set; }

    [ObservableProperty]
    public partial string NouveauTypeNom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursAjoutType { get; set; }

    public ObservableCollection<PeriodeFraisApiDto> PeriodesDisponibles { get; }

    [ObservableProperty]
    public partial PeriodeFraisApiDto? PeriodeSelectionnee { get; set; }

    [ObservableProperty]
    public partial string? ErreurPeriode { get; set; }

    [ObservableProperty]
    public partial string NouvellePeriodeLibelle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool EstEnCoursAjoutPeriode { get; set; }

    [ObservableProperty]
    public partial decimal? Montant { get; set; }

    [ObservableProperty]
    public partial string? ErreurMontant { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? Echeance { get; set; }

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    public AssignerFraisViewModel(
        EleveApiDto? eleveInitial, IReadOnlyList<EleveApiDto> elevesDisponibles, IReadOnlyList<InscriptionApiDto> inscriptions,
        IReadOnlyList<TypeFraisApiDto> typesFrais, IReadOnlyList<PeriodeFraisApiDto> periodesFrais,
        ITypeFraisRepository serviceTypesFrais, IPeriodeFraisRepository servicePeriodesFrais, IEcheancierRepository serviceEcheanciers)
    {
        _eleveVerrouille = eleveInitial is not null;
        _inscriptions = inscriptions;
        _serviceTypesFrais = serviceTypesFrais;
        _servicePeriodesFrais = servicePeriodesFrais;
        _serviceEcheanciers = serviceEcheanciers;

        ElevesDisponibles = elevesDisponibles;
        EleveSelectionne = eleveInitial;
        TypesDisponibles = new ObservableCollection<TypeFraisApiDto>(typesFrais);
        PeriodesDisponibles = new ObservableCollection<PeriodeFraisApiDto>(periodesFrais);
        TypeSelectionne = TypesDisponibles.FirstOrDefault();
        PeriodeSelectionnee = PeriodesDisponibles.FirstOrDefault();
    }

    [RelayCommand]
    private async Task AjouterTypeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouveauTypeNom))
        {
            ErreurType = "Entrez un nom avant d'ajouter.";
            return;
        }

        ErreurType = null;
        EstEnCoursAjoutType = true;
        try
        {
            var nom = NouveauTypeNom.Trim();
            var id = await _serviceTypesFrais.CreerTypeFraisAsync(
                new CreerTypeFraisApiRequest(nom, null, Obligatoire: true, Recurrent: true, MontantDefaut: null), CancellationToken.None);

            var nouveau = new TypeFraisApiDto(id, nom, null, true, true, null, Systeme: false, EtablissementId: null);
            TypesDisponibles.Add(nouveau);
            TypeSelectionne = nouveau;
            NouveauTypeNom = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurType = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurType = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutType = false;
        }
    }

    [RelayCommand]
    private async Task AjouterPeriodeAsync()
    {
        if (string.IsNullOrWhiteSpace(NouvellePeriodeLibelle))
        {
            ErreurPeriode = "Entrez un nom avant d'ajouter.";
            return;
        }

        ErreurPeriode = null;
        EstEnCoursAjoutPeriode = true;
        try
        {
            var libelle = NouvellePeriodeLibelle.Trim();
            var code = DeriverCode(libelle);
            var id = await _servicePeriodesFrais.CreerPeriodeFraisAsync(new CreerPeriodeFraisApiRequest(code, libelle), CancellationToken.None);

            var nouvelle = new PeriodeFraisApiDto(id, code, libelle, Systeme: false, EtablissementId: null);
            PeriodesDisponibles.Add(nouvelle);
            PeriodeSelectionnee = nouvelle;
            NouvellePeriodeLibelle = string.Empty;
        }
        catch (AppelApiEchoueException ex)
        {
            ErreurPeriode = ex.Message;
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            ErreurPeriode = TraducteurErreurs.VersMessageHumain(ex);
        }
        finally
        {
            EstEnCoursAjoutPeriode = false;
        }
    }

    [RelayCommand]
    private async Task AssignerAsync()
    {
        ErreurEleve = EleveSelectionne is null ? "Sélectionnez un élève." : null;
        ErreurType = TypeSelectionne is null ? "Sélectionnez ou ajoutez un type de frais." : null;
        ErreurPeriode = PeriodeSelectionnee is null ? "Sélectionnez ou ajoutez une période." : null;
        ErreurMontant = Montant is null or <= 0 ? "Le montant doit être strictement positif." : null;

        if (ErreurEleve is not null || ErreurType is not null || ErreurPeriode is not null || ErreurMontant is not null)
            return;

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            await _serviceEcheanciers.CreerEcheancierAsync(
                new CreerEcheancierApiRequest(EleveSelectionne!.Id, TypeSelectionne!.Id, PeriodeSelectionnee!.Id, Montant!.Value, Echeance?.DateTime),
                CancellationToken.None);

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
    private void Annuler()
    {
        if (!EstEnCours) Fermer(false);
    }

    /// <summary>Dérive un code technique à partir d'un libellé saisi
    /// librement (ex. "Trimestre 1" -&gt; "TRIMESTRE_1") : CreerPeriodeFraisApiRequest
    /// exige un code non vide, jamais saisi séparément ici pour garder ce
    /// formulaire d'ajout à un seul champ.</summary>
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
}
