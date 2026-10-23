using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Matieres;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>
/// Modale "Modifier une matière" (2026-09-20, même gabarit que
/// ModifierEnseignantView) : édite les seuls champs réellement mutables
/// d'une matière (Nom, Code, via PUT /api/matieres/{id}). Le Coefficient et
/// les Cycles de la maquette d'origine ne sont PAS ici — voir le commentaire
/// de tête de MatiereLigne : ce ne sont plus des champs uniques mais des
/// résumés dérivés de coefficients par niveau, gérés dans leur propre carte
/// de la fiche (MatieresFicheViewModel), pas dans ce formulaire d'identité.
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §53) : "Code" n'est PLUS traité
/// comme obligatoire — l'entité domaine Matiere, ModifierMatiereValidator
/// (serveur) et la colonne Postgres le traitent tous comme facultatif
/// (nullable, aucune règle NotEmpty) ; exiger une valeur côté client
/// bloquait la modification légitime d'une matière sans code. Validation
/// vivante ajoutée sur Nom/Code (bornes 100/30, alignées sur le serveur), au
/// lieu d'une vérification au seul clic "Enregistrer".
///
/// Revue d'équipe du 2026-10-05 (RAPPORT.md §56) : <see cref="EnregistrerAsync"/>
/// catche désormais aussi <see cref="DomainException"/> — même défaut, même
/// cause que le plantage corrigé le 2026-10-01 dans
/// MatieresFicheViewModel.AjouterCoefficientAsync. ServiceMatieresLocal
/// (implémentation SQLite réellement utilisée, hors-ligne-first) lève
/// DomainException("Matière introuvable.") si la matière a été archivée
/// entre l'ouverture de cette modale et le clic "Enregistrer" (scénario
/// réaliste : archivage depuis un autre poste, synchronisé en arrière-plan
/// pendant que la modale est ouverte) — sans ce catch, l'exception
/// s'échappait du [RelayCommand] async et faisait planter l'application.
/// </summary>
public sealed partial class ModifierMatiereViewModel : ModalViewModelBase<bool>
{
    private readonly MatiereLigne _matiere;
    private readonly IMatiereRepository _serviceMatieres;

    [ObservableProperty]
    public partial string Nom { get; set; }

    [ObservableProperty]
    public partial string? NomErreur { get; set; }

    [ObservableProperty]
    public partial string Code { get; set; }

    [ObservableProperty]
    public partial string? CodeErreur { get; set; }

    /// <summary>Place de la matière sur le bulletin : plus le nombre est petit, plus elle est haut. À égalité, l'ordre alphabétique.</summary>
    [ObservableProperty]
    public partial decimal? OrdreBulletin { get; set; }

    [ObservableProperty]
    public partial string GroupeBulletin { get; set; }

    [ObservableProperty]
    public partial string? GroupeBulletinErreur { get; set; }

    /// <summary>Indice de la nature dans <see cref="LibellesBulletin.Natures"/>.</summary>
    [ObservableProperty]
    public partial int NatureIndex { get; set; }

    public System.Collections.Generic.IReadOnlyList<string> LibellesNatures => LibellesBulletin.LibellesNatures;

    [ObservableProperty]
    public partial bool EstEnCours { get; set; }

    [ObservableProperty]
    public partial string? MessageErreur { get; set; }

    partial void OnNomChanged(string value) => ValiderNom();
    partial void OnCodeChanged(string value) => ValiderCode();
    partial void OnGroupeBulletinChanged(string value) =>
        GroupeBulletinErreur = value.Trim().Length > GenieSoft.Domain.Entities.Matiere.LongueurGroupeBulletinMax
            ? $"Le groupe ne doit pas dépasser {GenieSoft.Domain.Entities.Matiere.LongueurGroupeBulletinMax} caractères."
            : null;

    private void ValiderNom() =>
        NomErreur = string.IsNullOrWhiteSpace(Nom) ? "Le nom de la matière est obligatoire."
            : Nom.Trim().Length > 100 ? "Le nom de la matière ne doit pas dépasser 100 caractères."
            : null;

    /// <summary>Code facultatif (voir le commentaire de tête de la classe) :
    /// seule une longueur excessive est une erreur, jamais l'absence de
    /// valeur.</summary>
    private void ValiderCode() =>
        CodeErreur = Code.Trim().Length > 30 ? "Le code ne doit pas dépasser 30 caractères." : null;

    public ModifierMatiereViewModel(MatiereLigne matiere, IMatiereRepository serviceMatieres)
    {
        _matiere = matiere;
        _serviceMatieres = serviceMatieres;

        Nom = matiere.Nom;
        Code = matiere.Code ?? string.Empty;
        OrdreBulletin = matiere.OrdreBulletin;
        GroupeBulletin = matiere.GroupeBulletin ?? string.Empty;
        NatureIndex = LibellesBulletin.IndiceNature(matiere.Nature);
    }

    [RelayCommand]
    private async Task EnregistrerAsync()
    {
        ValiderNom();
        ValiderCode();

        if (NomErreur is not null || CodeErreur is not null || GroupeBulletinErreur is not null)
        {
            return;
        }

        EstEnCours = true;
        MessageErreur = null;
        try
        {
            var code = string.IsNullOrWhiteSpace(Code) ? null : Code.Trim();
            await _serviceMatieres.ModifierMatiereAsync(_matiere.Id, new ModifierMatiereApiRequest(
                    Nom, code,
                    new PresentationMatiereApi(
                        (int)Math.Max(0m, OrdreBulletin ?? 0m),
                        string.IsNullOrWhiteSpace(GroupeBulletin) ? null : GroupeBulletin.Trim(),
                        LibellesBulletin.NatureA(NatureIndex))),
                CancellationToken.None);
            Fermer(true);
        }
        catch (AppelApiEchoueException ex)
        {
            MessageErreur = ex.Message;
        }
        catch (DomainException ex)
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
}
