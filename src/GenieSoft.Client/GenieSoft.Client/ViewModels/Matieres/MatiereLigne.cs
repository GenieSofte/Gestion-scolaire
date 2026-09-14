using CommunityToolkit.Mvvm.ComponentModel;

namespace GenieSoft.Client.ViewModels.Matieres;

/// <summary>
/// Une ligne de la liste des matières (matieres.html:117-265 pour la mise en
/// forme d'origine), réduite aux champs réellement renvoyés par
/// GET /api/matieres : <c>MatiereDto</c>
/// (src/GenieSoft.Application/Matieres/Queries/ObtenirMatieres/MatiereDto.cs)
/// ne porte que Id/Nom/Code. Les colonnes Cycle, Coefficient et Enseignants de
/// la maquette d'origine sont RETIRÉES ici : elles n'ont aucune source de
/// données réelle (aucune ne serait "fausse" pour une ligne en particulier,
/// elle n'existerait simplement pour aucune matière chargée depuis l'Api) —
/// même politique de collapse honnête que la colonne "Statut" d'EleveLigne
/// (commit 6a78c5f, qui remplace Classe/Tuteur/Paiement/Dernière activité, ce
/// même DTO manquant). Le tableau ci-dessous (MatieresListeView) ne garde
/// donc que la colonne Matière.
///
/// ATTENTION NOMMAGE : type DIFFÉRENT de
/// GenieSoft.Client.ViewModels.Classes.MatiereLigne (Phase D2, tableau
/// "Matières et enseignants" de la fiche classe — 3 champs non mutables,
/// simple record positionnel). Même nom de classe, namespace différent
/// (GenieSoft.Client.ViewModels.Matieres ici) : aucun conflit qualifié, mais
/// ce fichier ne doit jamais toucher l'autre. Celui-ci a besoin d'un
/// EstSelectionne mutable (case à cocher de la colonne 0, matieres.html:118,
/// row-select) : partial + ObservableObject, même raisonnement
/// qu'EnseignantLigne/EleveLigne, pas le simple record positionnel de
/// l'autre MatiereLigne.
/// </summary>
public partial class MatiereLigne : ObservableObject
{
    /// <summary>Nom affiché dans cell-primary-name (matieres.html:121, etc.).</summary>
    public string Nom { get; }

    /// <summary>Initiales affichées dans l'avatar (2 premières lettres du
    /// nom, majuscules) — la maquette les codait en dur par ligne
    /// ("MA", "FR", …), impossible à reproduire depuis Nom seul sans
    /// hypothèse arbitraire ; calculées ici comme pour EleveLigne/
    /// EnseignantLigne.</summary>
    public string Initiales { get; }

    /// <summary>Code de la matière (ex. "MATH"), optionnel côté Api
    /// (MatiereDto.Code est nullable).</summary>
    public string? Code { get; }

    /// <summary>Sous-texte de cell-primary-sub (matieres.html:121, etc.,
    /// ex. "Code MATH") — masqué (chaîne vide) quand la matière n'a pas de
    /// code.</summary>
    public string CodeAffiche => Code is { Length: > 0 } ? $"Code {Code}" : string.Empty;

    [ObservableProperty]
    public partial bool EstSelectionne { get; set; }

    public MatiereLigne(string nom, string? code)
    {
        Nom = nom;
        Code = code;
        Initiales = nom.Length >= 2 ? nom[..2].ToUpperInvariant() : nom.ToUpperInvariant();
    }
}
