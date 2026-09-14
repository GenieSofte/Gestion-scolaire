using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using GenieSoft.Client.Controls;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente CarteScolaireView : carte-scolaire.html (319 lignes, tâche G5 —
/// DERNIER document imprimable de la Phase G, UC-008). Contrairement aux
/// documents précédents de la phase (bulletin/reçu/certificat, tous
/// .doc-sheet), cet écran introduit un NOUVEAU patron visuel .id-card*
/// (format ~CR80), page-scoped comme l'explique carte-scolaire.css:1-5 —
/// aucune extension de patron partagé, tout vit dans CarteScolaireView.axaml.
///
/// Onglet 1 "Carte individuelle" : recto/verso d'Aminata Souleymane,
/// entièrement statiques SAUF la case "Inclure un QR code de vérification"
/// (InclureQrCode ci-dessous), la SEULE vraie interactivité de cet écran —
/// elle pilote directement la visibilité du bloc QR du verso, assez simple
/// et autonome pour être câblée pour de vrai (contrairement aux modaux
/// complexes laissés inertes ailleurs dans le projet).
///
/// Onglet 2 "Planche de classe" : 10 cartes fixes (CartesClasse), même
/// principe que ClassesListeViewModel/ClasseCarte — aucune pagination ni
/// filtrage réel, la mention "Affichage de 1 à 10 sur 40 élèves" est un
/// texte littéral de la maquette (carte-scolaire.html:162), pas recalculé.
/// </summary>
public partial class CarteScolaireViewModel : ViewModelBase
{
    /// <summary>Fil d'Ariane (carte-scolaire.html:79-85). "Élèves" navigue
    /// vers eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans
    /// la maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic — même convention que BulletinViewModel/RecuViewModel/
    /// CertificatViewModel.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; } =
    [
        new("Élèves", false),
        new("Aminata Souleymane", false),
        new("Carte scolaire", true),
    ];

    /// <summary>Case "Inclure un QR code de vérification (optionnel —
    /// UC-008)" (carte-scolaire.html:108-111, id="qr-toggle", coché par
    /// défaut dans la maquette). Pilote IsVisible du bloc id-card-qr du
    /// verso (CarteScolaireView.axaml) — voir app.js:309-313 du prototype
    /// pour l'équivalent JS (qrToggle.addEventListener('change', …)),
    /// reproduit ici nativement par un binding, sans code-behind.</summary>
    [ObservableProperty]
    public partial bool InclureQrCode { get; set; } = true;

    /// <summary>Les 10 cartes de "Planche de classe" (carte-scolaire.html:
    /// 166-245), toutes en 3ème A, matricules NE-LSA-2026-0101 à 0110
    /// consécutifs — copiées exactement dans l'ordre du HTML source.</summary>
    public IReadOnlyList<EleveCarteLigne> CartesClasse { get; } =
    [
        new("MA", "Moussa Abdou", "NE-LSA-2026-0101"),
        new("RB", "Rahinatou Boubacar", "NE-LSA-2026-0102"),
        new("AB", "Ali Boureima", "NE-LSA-2026-0103"),
        new("RH", "Rakia Halidou", "NE-LSA-2026-0104"),
        new("YH", "Yacouba Hamidou", "NE-LSA-2026-0105"),
        new("ZH", "Zeinabou Hassane", "NE-LSA-2026-0106"),
        new("AS", "Aminata Souleymane", "NE-LSA-2026-0107"),
        new("RI", "Ramatou Issa", "NE-LSA-2026-0108"),
        new("IK", "Idi Karimou", "NE-LSA-2026-0109"),
        new("FO", "Fati Oumarou", "NE-LSA-2026-0110"),
    ];
}
