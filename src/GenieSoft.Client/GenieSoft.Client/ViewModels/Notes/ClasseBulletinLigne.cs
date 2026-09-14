namespace GenieSoft.Client.ViewModels.Notes;

/// <summary>
/// Une ligne du tableau "Génération par classe" (notes.html:329-339, onglet
/// Bulletins). Les 11 instances construites par NotesViewModel reprennent
/// telles quelles les 11 lignes de la maquette (une par classe de
/// l'établissement, classes.html) : aucune donnée inventée.
///
/// Simple record positionnel (pas d'ObservableObject), même raisonnement que
/// ClasseCarte (ViewModels/Classes/ClasseCarte.cs) : rien ici n'est mutable —
/// le bouton "Générer"/"Continuer" de chaque ligne est inerte (la vraie
/// génération de bulletin est hors périmètre, brief F3).
/// </summary>
/// <param name="Classe">Nom de la classe (ex. "6ème A").</param>
/// <param name="Effectif">Effectif de la classe (colonne is-numeric).</param>
/// <param name="MoyenneAffichee">"—" ou "12,4" (colonne is-numeric) — texte
/// littéral de la maquette, PAS recalculé depuis l'onglet "Saisie des notes"
/// (les deux onglets ne partagent aucune donnée réelle : une seule classe a
/// des notes saisies dans cette démo, "3ème A", ce n'est pas généralisable
/// aux 10 autres qui n'ont ici aucune note du tout).</param>
/// <param name="EstEnCours">Statut "En cours" (badge info) si vrai, "Non
/// commencé" (badge neutral) sinon — une seule classe est "En cours" dans la
/// maquette ("3ème A").</param>
/// <param name="LibelleBouton">"Générer" ou "Continuer" (notes.html:345,
/// data-classe-en-cours) — inerte, le toast de :539-547 est hors périmètre.</param>
public sealed record ClasseBulletinLigne(
    string Classe,
    int Effectif,
    string MoyenneAffichee,
    bool EstEnCours,
    string LibelleBouton)
{
    public string StatutLibelle => EstEnCours ? "En cours" : "Non commencé";

    /// <summary>Badge neutral (:339 etc.) — propriété explicite plutôt que la
    /// syntaxe de négation "{Binding !EstEnCours}" (supportée par Avalonia
    /// mais sans précédent dans ce projet) : même idiome qu'AbsenceLigne
    /// (EstEnAttente/EstJustifiee/EstDelaiDepasse, tous des booléens nommés
    /// distincts plutôt que des négations en XAML).</summary>
    public bool EstNonCommence => !EstEnCours;
}
