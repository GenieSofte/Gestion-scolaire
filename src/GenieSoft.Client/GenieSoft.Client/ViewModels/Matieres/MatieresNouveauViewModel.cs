using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Alimente MatieresNouveauView (matieres-nouveau.html, 222 lignes), qui
/// appelle réellement POST /api/matieres au submit.
///
/// <c>CreerMatiereCommand</c>
/// (src/GenieSoft.Application/Matieres/Commands/CreerMatiere/CreerMatiereCommand.cs)
/// n'accepte que Nom et Code : Coefficient et les 3 cases "Cycles concernés"
/// de la maquette d'origine (:106-119) n'ont donc aucun endpoint pour les
/// recevoir aujourd'hui. Contrairement aux colonnes de tableau retirées de
/// MatiereLigne (qui afficheraient une donnée inventée pour chaque matière),
/// ce sont ici de simples champs de saisie d'un formulaire de création : les
/// garder ne force à afficher aucune fausse donnée, seulement à ne pas les
/// envoyer. Même politique que la carte "Tuteur principal" d'ElevesNouveauView
/// (commit 6a78c5f) : conservés visibles et saisissables pour la fidélité de
/// l'écran, non validés, avec un texte d'aide (voir la Vue) signalant qu'ils
/// ne sont pas encore envoyés — plutôt que supprimés silencieusement.
/// </summary>
public partial class MatieresNouveauViewModel : ViewModelBase
{
    private readonly IMatiereRepository _serviceMatieres;

    /// <summary>Fil d'Ariane (matieres-nouveau.html:79-83). "Matières" navigue
    /// vers matieres.html dans la maquette ; comme ClassesNouveauViewModel.
    /// FilAriane, EstCourant=false suffit ici à poser le style "lien" sans
    /// rien déclencher au clic (navigation réelle différée).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Matières", false),
        new("Nouvelle matière", true),
    ];

    // ---------- Identité de la matière (matieres-nouveau.html:93-120) ----------

    [ObservableProperty]
    public partial string Nom { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string Code { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    /// <summary>Coefficient (:106-110, &lt;input type="number" min="1"
    /// required&gt;). decimal? plutôt qu'int? : même raisonnement que
    /// ClassesNouveauViewModel.EffectifMaximum — c'est le type de valeur
    /// natif de NumericUpDown, null représente le champ vide du HTML.
    /// N'EST PLUS validé ni envoyé (voir le commentaire de tête) :
    /// CreerMatiereCommand ne le reçoit pas, donc aucune erreur possible ici
    /// contrairement à la maquette d'origine.</summary>
    [ObservableProperty]
    public partial decimal? Coefficient { get; set; }

    /// <summary>Cases "Cycles concernés" (:113-118). Trois booléens
    /// indépendants (pas de sélection exclusive : plusieurs cycles possibles
    /// simultanément) — jamais validés, ni avant (brief D3) ni maintenant
    /// (non envoyés à l'Api, voir le commentaire de tête).</summary>
    [ObservableProperty]
    public partial bool CyclePrimaire { get; set; }

    [ObservableProperty]
    public partial bool CycleCollege { get; set; }

    [ObservableProperty]
    public partial bool CycleLycee { get; set; }

    // ---------- Barre d'action (matieres-nouveau.html:126-132) ----------

    [ObservableProperty]
    public partial bool EstEnvoiEnCours { get; set; }

    /// <summary>#form-status (:127). Texte par défaut avant toute
    /// interaction : "Aucune modification enregistrée".</summary>
    [ObservableProperty]
    public partial string StatutFormulaire { get; set; } = "Aucune modification enregistrée";

    // ---------- markDirty (matieres-nouveau.html:189-191) ----------
    //
    // Même choix que ClassesNouveauViewModel (voir son commentaire de tête) :
    // un partial void On<Propriete>Changed par champ de formulaire, chacun
    // appelant MarquerModifie() ci-dessous — y compris Coefficient/Cycles,
    // qui restent des champs de saisie réels même si non envoyés.

    partial void OnNomChanged(string value) => MarquerModifie();
    partial void OnCodeChanged(string value) => MarquerModifie();
    partial void OnCoefficientChanged(decimal? value) => MarquerModifie();
    partial void OnCyclePrimaireChanged(bool value) => MarquerModifie();
    partial void OnCycleCollegeChanged(bool value) => MarquerModifie();
    partial void OnCycleLyceeChanged(bool value) => MarquerModifie();

    private void MarquerModifie() => StatutFormulaire = "Modifications non enregistrées";

    public MatieresNouveauViewModel() : this(new ServiceMatieresLocal())
    {
    }

    public MatieresNouveauViewModel(IMatiereRepository serviceMatieres)
    {
        _serviceMatieres = serviceMatieres;
    }

    /// <summary>
    /// matieres-nouveau.html:200-218 (submit du formulaire) : POST réel
    /// /api/matieres avec Nom/Code uniquement — Coefficient et Cycles ne sont
    /// ni validés ni transmis (voir le commentaire de tête du fichier).
    /// </summary>
    [RelayCommand]
    private async Task Creer()
    {
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la matière est obligatoire." : null;
        CodeErreur = string.IsNullOrWhiteSpace(Code) ? "Le code est obligatoire." : null;

        if (NomErreur is not null || CodeErreur is not null)
        {
            // matieres-nouveau.html:209 : apostrophe typographique '’', pas '.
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
            Coefficient = null;
            CyclePrimaire = false;
            CycleCollege = false;
            CycleLycee = false;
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
        finally
        {
            EstEnvoiEnCours = false;
        }
    }
}
