using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Statut de paiement (finances.html, badge--success/warn/danger,
/// data-value 0/1/2 sur la colonne Statut). Mêmes trois valeurs que
/// EleveLigne.StatutPaiement (Eleves) — redéfini ici en propre pour cet
/// écran, même convention qu'AbsenceLigne.StatutJustification côté
/// Présences (F2) : chaque écran porte ses propres types de ligne, pas de
/// partage d'enum entre modules de fonctionnalité.</summary>
public enum StatutPaiement
{
    AJour,
    EnRetard,
    Impaye,
}

/// <summary>
/// Une ligne du tableau Finances (finances.html:137-305, une par &lt;tr&gt;).
/// Les 10 instances construites par FinancesViewModel reprennent telles
/// quelles les données de démonstration de la maquette (noms, matricules,
/// classes, montants, statuts, échéances) : aucune donnée inventée.
///
/// Partial + ObservableObject, même raisonnement qu'EleveLigne/AbsenceLigne :
/// EstSelectionne doit rester mutable et notifier son changement, c'est la
/// case à cocher de la colonne 0 qui pilote la barre de sélection groupée
/// (FinancesViewModel.NombreSelectionnes).
///
/// PayeDuLibelle/SoldeLibelle sont des chaînes déjà formatées, recopiées
/// telles quelles du texte des &lt;td&gt; sources (ex. "60 000 / 60 000 FCFA",
/// "30 000 FCFA") plutôt que calculées via ToString("N0") : la culture fr-FR
/// de .NET utilise l'espace insécable (U+00A0) comme séparateur de milliers,
/// alors que finances.html (et les vues déjà transcrites, ex.
/// ElevesFicheViewModel.cs:62-64) emploient l'espace normal (U+0020) —
/// espace normal donc conservé ici pour rester identique octet pour octet à
/// la maquette et cohérent avec le reste du projet (aucun convertisseur de
/// montant FCFA n'existe encore ailleurs dans le projet, voir le rapport de
/// tâche pour ce choix documenté).</summary>
public partial class PaiementLigne : ObservableObject
{
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (cell-primary,
    /// finances.html:140) — reprises telles quelles de la maquette.</summary>
    public string Initiales { get; }

    public string Matricule { get; }
    public string Classe { get; }

    /// <summary>Colonne "Payé / Dû" (finances.html:145 etc.), déjà formatée
    /// telle que la maquette l'affiche.</summary>
    public string PayeDuLibelle { get; }

    /// <summary>Montant déjà réglé, en FCFA (pas seulement pour l'affichage :
    /// pilote <see cref="EstPaye"/>, condition de visibilité de l'item "Voir
    /// le reçu" du dropdown — un reçu n'existe que s'il y a eu au moins un
    /// paiement, finances.css/brief F5).</summary>
    public int Paye { get; }

    /// <summary>Colonne "Solde" (finances.html:146 etc.), déjà formatée.</summary>
    public string SoldeLibelle { get; }

    /// <summary>Colonne "Échéance" (finances.html:147, class="text-muted") :
    /// "Réglée" pour les lignes à jour, une date sinon.</summary>
    public string Echeance { get; }

    public StatutPaiement Statut { get; }

    /// <summary>Libellé du badge (finances.html:148/165/199/etc.).</summary>
    public string StatutLibelle => Statut switch
    {
        StatutPaiement.AJour => "À jour",
        StatutPaiement.EnRetard => "En retard",
        StatutPaiement.Impaye => "Impayé",
        _ => string.Empty,
    };

    /// <summary>Trois booléens plutôt qu'une chaîne de classe de style — même
    /// idiome qu'EleveLigne.EstAJour/EstEnRetard/EstImpaye : Classes.success/
    /// warn/danger sont posées d'avance dans le DataTemplate, seule leur
    /// bascule est liée.</summary>
    public bool EstAJour => Statut == StatutPaiement.AJour;

    public bool EstEnRetard => Statut == StatutPaiement.EnRetard;

    public bool EstImpaye => Statut == StatutPaiement.Impaye;

    /// <summary>Condition de visibilité de l'item "Voir le reçu" du dropdown
    /// (brief F5) : visible seulement si au moins un paiement a été
    /// enregistré.</summary>
    public bool EstPaye => Paye > 0;

    /// <summary>Condition de visibilité de l'item "Envoyer un rappel" du
    /// dropdown (brief F5) : visible seulement si le paiement n'est pas à
    /// jour (En retard OU Impayé).</summary>
    public bool EstNonAJour => Statut != StatutPaiement.AJour;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public PaiementLigne(
        string nom,
        string initiales,
        string matricule,
        string classe,
        string payeDuLibelle,
        int paye,
        string soldeLibelle,
        string echeance,
        StatutPaiement statut)
    {
        Nom = nom;
        Initiales = initiales;
        Matricule = matricule;
        Classe = classe;
        PayeDuLibelle = payeDuLibelle;
        Paye = paye;
        SoldeLibelle = soldeLibelle;
        Echeance = echeance;
        Statut = statut;
    }
}
