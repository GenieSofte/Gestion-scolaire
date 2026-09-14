using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente RecuView : le reçu de paiement d'Aminata Souleymane
/// (recu.html, 214 lignes, tâche G3 — document imprimable de la Phase G).
/// Réutilise INTÉGRALEMENT les patrons doc-sheet/doc-letterhead/
/// doc-info-grid (Phase F1) et doc-signatures (Phase G2) — aucune extension
/// de patron partagé nécessaire cette fois.
///
/// Comme BulletinViewModel, tout le contenu de l'en-tête (doc-info-grid),
/// du tableau de paiement et du paragraphe "solde restant" est statique,
/// écrit directement dans RecuView.axaml : seule la collection du fil
/// d'Ariane nécessite une propriété liée ici.
/// </summary>
public sealed class RecuViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (recu.html:78-83). "Élèves" navigue vers
    /// eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Aminata Souleymane", false),
        new("Reçu", true),
    ];
}
