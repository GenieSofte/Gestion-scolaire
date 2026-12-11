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
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §53) : "Code" n'est PLUS traité
/// comme obligatoire — même correctif et même raison que
/// ModifierMatiereViewModel (le domaine/serveur/la base le traitent tous
/// comme facultatif). Validation vivante ajoutée sur Nom/Code (bornes
/// 100/30, alignées sur CreerMatiereValidator).
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §55) : "Annuler" et le maillon
/// "Matières" du fil d'Ariane étaient tous deux totalement inertes — aucune
/// commande, aucune implémentation d'IDemandeNavigation. Même correctif,
/// à l'identique, que ClassesNouveauViewModel/ElevesNouveauViewModel
/// (RAPPORT.md §44) : les deux naviguent désormais réellement vers la liste.
/// </summary>
public partial class MatieresNouveauViewModel : ViewModelBase, IDemandeNavigation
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

    partial void OnNomChanged(string value)
    {
        MarquerModifie();
        ValiderNom();
    }

    partial void OnCodeChanged(string value)
    {
        MarquerModifie();
        ValiderCode();
    }

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la matière est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom de la matière ne doit pas dépasser 100 caractères."
            : null;

    /// <summary>Code facultatif (voir le commentaire de tête de la classe) :
    /// seule une longueur excessive est une erreur, jamais l'absence de
    /// valeur.</summary>
    private void ValiderCode() =>
        CodeErreur = Code.Trim().Length > 30 ? "Le code ne doit pas dépasser 30 caractères." : null;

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
        ValiderNom();
        ValiderCode();

        if (NomErreur is not null || CodeErreur is not null)
        {
            StatutFormulaire = "Corrigez les champs en rouge avant d’enregistrer";
            return;
        }

        EstEnvoiEnCours = true;
        StatutFormulaire = "Enregistrement…";
        try
        {
            var code = string.IsNullOrWhiteSpace(Code) ? null : Code.Trim();
            var requete = new CreerMatiereApiRequest(Nom, code);
            await _serviceMatieres.CreerMatiereAsync(requete, CancellationToken.None);

            Nom = string.Empty;
            Code = string.Empty;
            StatutFormulaire = "Matière créée avec succès."; ServiceNotifications.Instance.Succes(StatutFormulaire);
        }
        catch (AppelApiEchoueException ex)
        {
            StatutFormulaire = ex.Message; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (DomainException ex)
        {
            StatutFormulaire = ex.Message; ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            StatutFormulaire = TraducteurErreurs.VersMessageHumain(ex); ServiceNotifications.Instance.Echec(StatutFormulaire);
        }
        finally
        {
            EstEnvoiEnCours = false;
        }
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    [RelayCommand]
    private void Annuler()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "matieres");
    }

    /// <summary>Appelé par le code-behind de la vue sur Breadcrumb.MaillonClique
    /// (le maillon "Matières", jamais le maillon courant "Nouvelle matière").</summary>
    public void RetournerVersListe()
    {
        if (!EstEnvoiEnCours) NavigationDemandee?.Invoke(this, "matieres");
    }
}
