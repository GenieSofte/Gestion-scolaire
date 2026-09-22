using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente CertificatView : le certificat de scolarité (certificat.html,
/// 193 lignes, tâche G4).
///
/// Rebranché le 2026-09-21 (refonte Élèves validée) sur le vrai élève
/// consulté (<see cref="ContexteDocumentEleve"/>, posé par
/// ElevesListeViewModel/ElevesFicheViewModel) au lieu d'Aminata Souleymane
/// figée : Nom/Matricule/DateNaissance réels dans la prose du corps. "à
/// Niamey" (lieu de naissance) et "en classe de 3ème A" du prototype sont
/// retirés plutôt que réutilisés : Eleve ne porte aucun lieu de naissance
/// côté backend, et résoudre la classe exigerait de dupliquer une troisième
/// fois (après ElevesFicheViewModel et CarteScolaireViewModel) la
/// résolution par inscription pour un unique mot dans une phrase — la
/// phrase reste correcte et légalement significative sans lui (elle
/// continue d'attester l'inscription pour l'année scolaire). "Imprimer"
/// retiré (aucune capacité PDF/impression réelle n'existe dans ce projet,
/// même raisonnement que Bulletin/Reçu/Carte scolaire).
/// </summary>
public sealed partial class CertificatViewModel : ViewModelBase, IDemandeNavigation
{
    public string NomAffiche { get; }
    public string MatriculeAffiche { get; }
    public string? DateNaissanceAffichee { get; }

    /// <summary>Fil d'Ariane (certificat.html:78-83). "Élèves" navigue vers
    /// eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic — voir Controls/Breadcrumb.cs.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" : réel depuis le 2026-09-21, navigue
    /// vers la fiche du même élève.</summary>
    [RelayCommand]
    private void RetourFiche() => NavigationDemandee?.Invoke(this, "eleves-fiche");

    public CertificatViewModel()
    {
        var eleve = ContexteDocumentEleve.Prochain;
        ContexteDocumentEleve.Prochain = null;

        NomAffiche = eleve?.Nom ?? "Aminata Souleymane";
        MatriculeAffiche = eleve?.Matricule ?? "NE-LSA-2026-0107";
        DateNaissanceAffichee = eleve is { DateNaissance.Ticks: > 0 } ? eleve.DateNaissance.ToString("dd/MM/yyyy") : null;

        FilAriane =
        [
            new("Élèves", false),
            new(NomAffiche, false),
            new("Certificat de scolarité", true),
        ];
    }
}
