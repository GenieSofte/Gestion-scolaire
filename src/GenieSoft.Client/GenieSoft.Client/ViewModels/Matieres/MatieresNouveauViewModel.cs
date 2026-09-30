using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Alimente MatieresNouveauView, qui appelle réellement POST /api/matieres
/// au submit.
///
/// Retravaillée le 2026-09-20 (recommandation UX/UI validée) : Coefficient et
/// les 3 cases "Cycles concernés" de la maquette d'origine sont RETIRÉS —
/// pas seulement non envoyés comme avant. Un coefficient de matière est
/// rattaché à un niveau de classe ET une année scolaire (CoefficientMatiere),
/// jamais à la matière seule ; il ne peut donc logiquement être configuré
/// qu'après la création de la matière (il référence son identifiant) — voir
/// la carte "Coefficients par niveau" de MatieresFicheViewModel. Nom + Code
/// sont désormais la totalité, honnête, de ce formulaire.
/// </summary>
public partial class MatieresNouveauViewModel : ViewModelBase
{
    private readonly IMatiereRepository _serviceMatieres;

    /// <summary>Fil d'Ariane (matieres-nouveau.html:79-83).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Matières", false),
        new("Nouvelle matière", true),
    ];

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnCodeChanged(string value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public MatieresNouveauViewModel() : this(ConteneurApplication.Fournisseur.GetRequiredService<IMatiereRepository>())
    {
    }

    public MatieresNouveauViewModel(IMatiereRepository serviceMatieres)
    {
        _serviceMatieres = serviceMatieres;
    }

    [RelayCommand]
    private async Task Creer()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la matière est obligatoire." : null;
        CodeErreur = string.IsNullOrWhiteSpace(Code) ? "Le code est obligatoire." : null;

        if (NomErreur is not null || CodeErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var requete = new CreerMatiereApiRequest(Nom, Code);
            await _serviceMatieres.CreerMatiereAsync(requete, CancellationToken.None);

            Nom = string.Empty;
            Code = string.Empty;
            StatutFormulaire = "Matière créée avec succès.";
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
