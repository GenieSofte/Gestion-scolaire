using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Utilisateurs;

/// <summary>
/// Alimente UtilisateursFicheView : la fiche détail d'un utilisateur
/// (utilisateurs-fiche.html, 298 lignes).
///
/// Recâblée le 2026-09-22 (réplication du patron de navigation paramétrée déjà
/// posé par ElevesFicheViewModel/EnseignantsFicheViewModel/ClassesFicheViewModel/
/// MatieresFicheViewModel — "Voir la fiche" ciblait déjà cet écran depuis
/// UtilisateursListeView, mais restait inerte faute de navigation réelle,
/// voir son commentaire de tête) : l'identité affichée vient désormais de
/// ContexteFicheUtilisateur.Prochain quand la navigation arrive de
/// UtilisateursListeViewModel ; à défaut (sélection depuis le harnais de
/// démonstration MainViewModel.Ecrans), elle retombe sur l'utilisateur de
/// démonstration d'origine (Amadou Souley).
///
/// Comme MatieresFicheViewModel/EnseignantsFicheViewModel, cette fiche reste
/// pour le reste démonstrative et statique : aucune section n'a besoin d'une
/// collection liée (le composant role-list ne porte que 2 lignes fixes,
/// brief D4) — Rôles/Téléphone/Email/Sécurité du compte restent écrits
/// directement dans UtilisateursFicheView.axaml, UtilisateurResumeDto (GET
/// /api/utilisateurs) ne portant aujourd'hui aucune de ces données (voir
/// UtilisateurLigne). Seuls identité (nom, initiales, identifiant, statut) et
/// la navigation (aller ET retour) sont désormais réels.
///
/// Aucune action (Modifier les rôles -> modal-roles, menu "…" -> Désactiver
/// ce compte) n'est câblée : toujours hors périmètre, comme documenté dans
/// le brief D4.
/// </summary>
public sealed partial class UtilisateursFicheViewModel : ViewModelBase, IDemandeNavigation
{
    private readonly UtilisateurLigne? _utilisateur;

    public string NomAffiche { get; }
    public string InitialesAffichees { get; }
    public string IdentifiantAffiche { get; }
    public bool ActifAffiche { get; }
    public string StatutAffiche { get; }

    /// <summary>Fil d'Ariane (utilisateurs-fiche.html:78-82).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    public UtilisateursFicheViewModel()
    {
        _utilisateur = ContexteFicheUtilisateur.Prochain;
        ContexteFicheUtilisateur.Prochain = null;

        NomAffiche = _utilisateur?.Nom ?? "Amadou Souley";
        InitialesAffichees = _utilisateur?.Initiales ?? "AS";
        IdentifiantAffiche = _utilisateur?.Identifiant ?? "amadou.souley";
        ActifAffiche = _utilisateur?.Actif ?? true;
        StatutAffiche = _utilisateur?.StatutLibelle ?? "Actif";

        FilAriane =
        [
            new("Utilisateurs", false),
            new(NomAffiche, true),
        ];
    }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>Bouton retour (utilisateurs-fiche.html:85) : cible réellement
    /// la liste des utilisateurs — même patron que les fiches précédentes.</summary>
    [RelayCommand]
    private void Retour() => NavigationDemandee?.Invoke(this, "utilisateurs");
}
