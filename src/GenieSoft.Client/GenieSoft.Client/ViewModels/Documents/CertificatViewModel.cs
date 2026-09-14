using System.Collections.Generic;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente CertificatView : le certificat de scolarité d'Aminata Souleymane
/// (certificat.html, 193 lignes, tâche G4 — document imprimable le plus
/// simple de toute la Phase G, certificat.css se le dit lui-même : "reprend
/// .doc-sheet/.doc-letterhead tels quels… pas de tableau de données, juste un
/// paragraphe de certification formel"). Réutilise INTÉGRALEMENT les patrons
/// doc-sheet/doc-letterhead (Phase F1) et doc-signature-line SEUL (Phase G2,
/// pas doc-signatures/doc-signature : un seul signataire ici, pas plusieurs
/// côte à côte) — aucune extension de patron partagé nécessaire.
///
/// Comme BulletinViewModel/RecuViewModel, tout le contenu (prose du corps du
/// certificat, bloc signature) est statique, écrit directement dans
/// CertificatView.axaml : seule la collection du fil d'Ariane nécessite une
/// propriété liée ici. Contrairement aux deux, ce document n'a même pas de
/// doc-info-grid ni de tableau : tout tient en 5 paragraphes de prose.
/// </summary>
public sealed class CertificatViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (certificat.html:78-83). "Élèves" navigue vers
    /// eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans la
    /// maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic — voir Controls/Breadcrumb.cs. Contrairement à Bulletin/Reçu, le
    /// 3e maillon ici n'est PAS raccourci : certificat.html:83 écrit déjà
    /// "Certificat de scolarité" en toutes lettres dans breadcrumb-current
    /// (alors que bulletin.html/recu.html y écrivent "Bulletin"/"Reçu",
    /// plus courts que leur propre titre de page).</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Aminata Souleymane", false),
        new("Certificat de scolarité", true),
    ];
}
