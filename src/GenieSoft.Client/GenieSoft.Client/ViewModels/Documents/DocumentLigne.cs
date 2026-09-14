using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Type de document généré (documents.html, badge--info/success/neutral
/// sur la colonne Type). Quatre valeurs, contrairement aux trois de
/// StatutPaiement (Finances)/EleveLigne.StatutPaiement : même convention que
/// ces écrans (chaque écran porte son propre type de ligne, pas de partage
/// d'enum entre modules de fonctionnalité), mais un badge de plus ici
/// (Certificat) et deux valeurs qui partagent la même variante neutre (voir
/// <see cref="EstBadgeNeutral"/>).</summary>
public enum TypeDocument
{
    Bulletin,
    Recu,
    CarteScolaire,
    Certificat,
}

/// <summary>
/// Une ligne du tableau Documents (documents.html:114-210, une par &lt;tr&gt;).
/// Les 7 instances construites par DocumentsViewModel reprennent telles
/// quelles les données de démonstration de la maquette (noms, types, élèves
/// concernés, dates) : aucune donnée inventée.
///
/// Partial + ObservableObject, même raisonnement qu'EleveLigne/MatiereLigne/
/// PaiementLigne : EstSelectionne doit rester mutable et notifier son
/// changement, c'est la case à cocher de la colonne 0 qui pilote la barre de
/// sélection groupée (DocumentsViewModel.NombreSelectionnes).
///
/// Contrairement à MatiereLigne/PaiementLigne, la colonne "Document"
/// (cell-primary, documents.html:116-120 etc.) n'a PAS de sous-titre sous le
/// nom (pas de matricule ni de code) — brief G1 : un seul TextBlock dans le
/// DataTemplate, pas de StackPanel à deux lignes.
/// </summary>
public partial class DocumentLigne : ObservableObject
{
    /// <summary>Nom affiché dans cell-primary-name (documents.html:118 etc.,
    /// ex. "Bulletin T1 2026–2027").</summary>
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (cell-primary,
    /// documents.html:117 etc.) — reprises telles quelles de la maquette
    /// (ex. "BU", "RE", "CA", "CE").</summary>
    public string Initiales { get; }

    public TypeDocument Type { get; }

    /// <summary>Libellé du badge Type (documents.html:121/135/149/etc.).</summary>
    public string TypeLibelle => Type switch
    {
        TypeDocument.Bulletin => "Bulletin",
        TypeDocument.Recu => "Reçu",
        TypeDocument.CarteScolaire => "Carte scolaire",
        TypeDocument.Certificat => "Certificat",
        _ => string.Empty,
    };

    /// <summary>Trois booléens plutôt qu'une chaîne de classe de style — même
    /// idiome qu'EleveLigne.EstAJour/EstEnRetard/EstImpaye : Classes.info/
    /// success/neutral sont posées d'avance dans le DataTemplate, seule leur
    /// bascule est liée. Bulletin -> badge--info (:121), Reçu -> badge--success
    /// (:135), Carte scolaire ET Certificat -> badge--neutral (:149/:205,
    /// même variante pour les deux types non consultables).</summary>
    public bool EstBadgeInfo => Type == TypeDocument.Bulletin;

    public bool EstBadgeSuccess => Type == TypeDocument.Recu;

    public bool EstBadgeNeutral => Type is TypeDocument.CarteScolaire or TypeDocument.Certificat;

    /// <summary>Colonne "Élève concerné" (documents.html:122 etc.), texte
    /// simple (PAS cell-primary) — ex. "Aminata Souleymane · 3ème A".</summary>
    public string Eleve { get; }

    /// <summary>Colonne "Date" (documents.html:123 etc., class="text-muted"),
    /// déjà formatée telle que la maquette l'affiche (ex. "5 sept. 2026").</summary>
    public string Date { get; }

    /// <summary>Pilote laquelle des deux actions de ligne est visible (brief
    /// G1) : Bulletin/Reçu sont "consultables" -> bouton IconChevronRight
    /// "Voir" (documents.html:124/138/166/194, cible bulletin.html/recu.html,
    /// hors périmètre — inerte). Carte scolaire/Certificat n'ont pas
    /// d'écran de consultation dans la maquette : bouton IconDownload
    /// "Télécharger" à la place (:152/180/208), voir
    /// <see cref="EstTelechargeable"/>.</summary>
    public bool EstConsultable => Type is TypeDocument.Bulletin or TypeDocument.Recu;

    /// <summary>Inverse exact d'<see cref="EstConsultable"/> : les deux
    /// booléens pilotent chacun un Button à IsVisible opposé dans le
    /// DataTemplate (pas un Flyout, brief G1) plutôt qu'un seul booléen
    /// negation-bindé (Avalonia n'a pas d'opérateur "!" dans les bindings
    /// simples sans convertisseur dédié).</summary>
    public bool EstTelechargeable => !EstConsultable;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public DocumentLigne(
        string nom,
        string initiales,
        TypeDocument type,
        string eleve,
        string date)
    {
        Nom = nom;
        Initiales = initiales;
        Type = type;
        Eleve = eleve;
        Date = date;
    }
}
