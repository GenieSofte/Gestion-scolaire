using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GenieSoft.Client.Controls;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// Alimente CarteScolaireView : carte-scolaire.html (319 lignes, tâche G5 —
/// DERNIER document imprimable de la Phase G, UC-008).
///
/// Onglet 1 "Carte individuelle" — rebranché le 2026-09-21 (refonte Élèves
/// validée) sur le vrai élève consulté (<see cref="ContexteDocumentEleve"/>,
/// posé par ElevesListeViewModel/ElevesFicheViewModel) au lieu d'Aminata
/// Souleymane figée : Nom/Matricule/Initiales/DateNaissance réels. "Née le …"
/// n'est affiché que si la date de naissance est connue (élève de secours,
/// aucune navigation entrante). "Imprimer" retiré (aucune capacité PDF/
/// impression réelle n'existe dans ce projet, même raisonnement que Bulletin/
/// Reçu). "3ème A" reste littéral : résoudre la classe demanderait de
/// dupliquer la résolution par inscription d'ElevesFicheViewModel pour un
/// document dont le prototype ne montre de toute façon la classe qu'à titre
/// décoratif — hors périmètre de ce chantier (Carte scolaire n'est pas la
/// fiche elle-même).
///
/// Onglet 2 "Planche de classe" : 10 cartes fixes (CartesClasse), même
/// principe que ClassesListeViewModel/ClasseCarte — aucune pagination ni
/// filtrage réel, la mention "Affichage de 1 à 10 sur 40 élèves" est un
/// texte littéral de la maquette (carte-scolaire.html:162), pas recalculé.
/// Hors périmètre du rebranchement 2026-09-21 : afficherait les vrais
/// camarades de classe de l'élève consulté, un chantier distinct (liste
/// paginée d'une classe entière) de la simple identité d'un élève déjà
/// montré partout ailleurs dans ce projet.
/// </summary>
public partial class CarteScolaireViewModel : ViewModelBase, IDemandeNavigation
{
    public string NomAffiche { get; }
    public string InitialesAffichees { get; }
    public string MatriculeAffiche { get; }
    public string? DateNaissanceAffichee { get; }

    /// <summary>Fil d'Ariane (carte-scolaire.html:79-85). "Élèves" navigue
    /// vers eleves.html et "Aminata Souleymane" vers eleves-fiche.html dans
    /// la maquette ; la vraie navigation entre écrans est hors périmètre de
    /// cette phase, donc EstCourant=false sur les 2 premiers maillons
    /// suffit à leur donner le style "lien" sans jamais rien déclencher au
    /// clic — même convention que BulletinViewModel/RecuViewModel/
    /// CertificatViewModel.</summary>
    public IReadOnlyList<BreadcrumbItem> FilAriane { get; }

    /// <inheritdoc />
    public event EventHandler<string>? NavigationDemandee;

    /// <summary>"Retour à la fiche" (:92) : réel depuis le 2026-09-21,
    /// navigue vers la fiche du même élève.</summary>
    [RelayCommand]
    private void RetourFiche()
    {
        NavigationDemandee?.Invoke(this, "eleves-fiche");
    }

    /// <summary>Case "Inclure un QR code de vérification (optionnel —
    /// UC-008)" (carte-scolaire.html:108-111, id="qr-toggle", coché par
    /// défaut dans la maquette). Pilote IsVisible du bloc id-card-qr du
    /// verso (CarteScolaireView.axaml) — voir app.js:309-313 du prototype
    /// pour l'équivalent JS (qrToggle.addEventListener('change', …)),
    /// reproduit ici nativement par un binding, sans code-behind.</summary>
    [ObservableProperty]
    public partial bool InclureQrCode { get; set; } = true;

    public CarteScolaireViewModel()
    {
        var eleve = ContexteDocumentEleve.Prochain;
        ContexteDocumentEleve.Prochain = null;

        NomAffiche = eleve?.Nom ?? "Aminata Souleymane";
        InitialesAffichees = eleve?.Initiales ?? "AS";
        MatriculeAffiche = eleve?.Matricule ?? "NE-LSA-2026-0107";
        DateNaissanceAffichee = eleve is { DateNaissance.Ticks: > 0 }
            ? $"Née le {eleve.DateNaissance:dd/MM/yyyy}"
            : null;

        FilAriane =
        [
            new("Élèves", false),
            new(NomAffiche, false),
            new("Carte scolaire", true),
        ];
    }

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
