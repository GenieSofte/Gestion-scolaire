using System;
using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Comportement attaché posé sur un Grid par le sélecteur de style
/// "Grid.form-grid" (Resources/Utilitaires.axaml), pour répartir ses enfants
/// sur un nombre de colonnes calculé à partir de la largeur mesurée du Grid
/// (auto-flow, comme CSS Grid `repeat(auto-fit, minmax(LargeurMinColonne,
/// 1fr))`), plafonné par <see cref="ColonnesMaxProperty"/>.
///
/// Existe parce que Grid.ColumnDefinitions n'est PAS un AvaloniaProperty
/// (vérifié à la compilation : Avalonia refuse tout Setter de Style qui le
/// cible, message "ColumnDefinitions is not an AvaloniaProperty") — seules
/// RowSpacing/ColumnSpacing le sont. Un Style ne peut donc jamais poser les
/// colonnes elles-mêmes ; il ne peut poser qu'une AttachedProperty stylable
/// (EstActif, ci-dessous) qui, une fois vraie, prend la main en code pour
/// écrire ColumnDefinitions à la main et la tenir à jour à chaque
/// changement de largeur mesurée du Grid.
///
/// Chaque enfant est replacé en auto-flow par ordre de déclaration XAML
/// (grille.Children itère dans cet ordre), EN RESPECTANT son
/// Grid.ColumnSpan (clampé à colonnesVoulues) : un enfant de span 2 fait
/// sauter le curseur à la rangée suivante s'il ne tient pas dans la
/// cellule courante, exactement comme l'auto-flow de CSS Grid — corrigé le
/// 2026-09-21 (voir AppliquerColonnes), la version d'origine ignorait
/// ColumnSpan et décalait tout enfant suivant un champ pleine largeur. Les
/// attributs Grid.Row/Grid.Column posés dans le XAML consommateur sont
/// ignorés par ce comportement une fois EstActif=True ; les laisser dans
/// le XAML pour la lisibilité visuelle du gabarit source n'a pas d'effet
/// néfaste.
///
/// ColonnesMax vaut 2 par défaut — comportement inchangé pour les 9 autres
/// écrans qui posent Classes="form-grid" sans le préciser (Matières,
/// Enseignants, Classes, Utilisateurs, Notes, Présences, Statistiques,
/// Paramètres, Inscriptions). ElevesNouveauView est seul à poser une valeur
/// plus grande (voir ce fichier), pour occuper la largeur disponible sur un
/// écran large plutôt que de rester plafonné à 2 champs par ligne quel que
/// soit l'espace restant.
/// </summary>
public static class GrilleFormulaire
{
    private const double SeuilReplisement = 640;
    private const double LargeurMinColonne = 300;

    public static readonly AttachedProperty<bool> EstActifProperty =
        AvaloniaProperty.RegisterAttached<Grid, bool>("EstActif", typeof(GrilleFormulaire));

    public static readonly AttachedProperty<int> ColonnesMaxProperty =
        AvaloniaProperty.RegisterAttached<Grid, int>("ColonnesMax", typeof(GrilleFormulaire), defaultValue: 2);

    // Marque les Grid déjà câblés (abonnement Visual.BoundsProperty posé),
    // pour que le passage à true de EstActif ne le fasse qu'une seule fois
    // par Grid — sans cette garde, AddClassHandler se redéclenche à CHAQUE
    // changement de valeur de la propriété : si EstActif basculait un jour
    // à l'exécution (false puis true), la version sans garde ajouterait un
    // abonnement PropertyChanged de plus à chaque bascule (fuite : N
    // abonnements après N bascules). Pas de chemin de démontage pour
    // EstActif=false : aucun consommateur actuel n'en a besoin, et il n'y a
    // rien à nettoyer tant que le Grid lui-même n'est pas détruit
    // (l'abonnement meurt avec lui).
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Grid, object> GrillesCablees = new();

    // Mémorise le VRAI Grid.ColumnSpan d'origine de chaque enfant (posé par
    // XAML/Style, ex. Border.field-full -> 2), capturé au tout premier
    // passage de ce contrôle dans AppliquerColonnes. Indispensable : cette
    // méthode réécrit Grid.ColumnSpan sur chaque enfant à CHAQUE appel (pour
    // le rendu), donc une relecture directe de Grid.GetColumnSpan à l'appel
    // suivant renverrait la valeur déjà clampée par le passage précédent,
    // pas l'originale — un champ field-full (span=2) vu une première fois
    // avec colonnesVoulues=1 (cas réel : le tout premier appel a lieu à
    // l'attache, quand grille.Bounds.Width vaut encore 0, donc 1 seule
    // colonne) verrait son span écrasé à 1 pour toujours, sans jamais
    // pouvoir redevenir 2 même une fois la vraie largeur mesurée.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> EnverguresOriginales = new();

    static GrilleFormulaire()
    {
        EstActifProperty.Changed.AddClassHandler<Grid>((grille, _) =>
        {
            if (!GetEstActif(grille) || GrillesCablees.TryGetValue(grille, out var dejaCablee))
            {
                return;
            }

            GrillesCablees.Add(grille, grille);

            AppliquerColonnes(grille, grille.Bounds.Width);
            grille.PropertyChanged += (_, e) =>
            {
                if (e.Property == Visual.BoundsProperty)
                {
                    AppliquerColonnes(grille, grille.Bounds.Width);
                }
            };
        });
    }

    public static void SetEstActif(Grid grille, bool valeur) => grille.SetValue(EstActifProperty, valeur);

    public static bool GetEstActif(Grid grille) => grille.GetValue(EstActifProperty);

    public static void SetColonnesMax(Grid grille, int valeur) => grille.SetValue(ColonnesMaxProperty, valeur);

    public static int GetColonnesMax(Grid grille) => grille.GetValue(ColonnesMaxProperty);

    /// <summary>Nombre de colonnes pour une largeur disponible donnée : une
    /// colonne pleine largeur sous <see cref="SeuilReplisement"/> (640px,
    /// recopié de design-system.css:256, @media max-width:640px — ce n'est
    /// PAS un des points de rupture D3 du projet, propre à cette grille),
    /// puis une colonne de plus toutes les <see cref="LargeurMinColonne"/>
    /// (300px, largeur confortable pour une paire étiquette+champ), sans
    /// jamais dépasser colonnesMax.</summary>
    public static int CalculerColonnes(double largeurDisponible, int colonnesMax)
    {
        if (largeurDisponible < SeuilReplisement)
        {
            return 1;
        }

        var colonnes = (int)(largeurDisponible / LargeurMinColonne);
        return Math.Clamp(colonnes, 1, colonnesMax);
    }

    private static void AppliquerColonnes(Grid grille, double largeur)
    {
        var colonnesMax = GetColonnesMax(grille);
        var colonnesVoulues = CalculerColonnes(largeur, colonnesMax);

        // Évite de rejouer le repositionnement à chaque pixel de
        // redimensionnement quand le nombre de colonnes n'a pas changé.
        if (grille.ColumnDefinitions.Count == colonnesVoulues)
        {
            return;
        }

        grille.ColumnDefinitions = new ColumnDefinitions(string.Join(",", System.Linq.Enumerable.Repeat("*", colonnesVoulues)));

        // Auto-flow avec prise en compte de Grid.ColumnSpan (corrigé le
        // 2026-09-21, bug remonté par l'utilisateur) : la version
        // précédente plaçait chaque enfant par pur index%colonnes sans
        // jamais lire son ColumnSpan — un enfant "field-full" (span=2,
        // Style Border.field-full, Resources/Utilitaires.axaml) au milieu
        // du flux ne "consommait" qu'UNE cellule aux yeux de l'algorithme,
        // décalant tout ce qui suit d'une cellule et écrasant le champ
        // suivant sur la moitié de la largeur du field-full (constaté sur
        // l'onglet Identité de Paramètres : "Cycles proposés" écrasé à
        // mi-largeur, collé contre "Fonction du signataire"). Seul ce
        // fichier (ParametresView.axaml) pose Classes="field-full" dans un
        // form-grid à ce jour — les 8 autres écrans consommateurs de
        // form-grid n'ont que des champs à 1 cellule, donc un span
        // implicitement clampé à 1 ne change rien pour eux.
        var colonne = 0;
        var rangee = 0;
        foreach (var enfant in grille.Children)
        {
            if (enfant is not Control controle)
            {
                continue;
            }

            if (!EnverguresOriginales.TryGetValue(controle, out var boxed))
            {
                boxed = Grid.GetColumnSpan(controle);
                EnverguresOriginales.Add(controle, boxed);
            }

            var envergure = Math.Clamp((int)boxed, 1, colonnesVoulues);
            if (colonne + envergure > colonnesVoulues)
            {
                colonne = 0;
                rangee++;
            }

            Grid.SetColumn(controle, colonne);
            Grid.SetRow(controle, rangee);
            Grid.SetColumnSpan(controle, envergure);

            colonne += envergure;
            if (colonne >= colonnesVoulues)
            {
                colonne = 0;
                rangee++;
            }
        }

        var nombreRangees = Math.Max(colonne == 0 ? rangee : rangee + 1, 1);
        var rangees = new RowDefinitions();
        for (var i = 0; i < nombreRangees; i++)
        {
            rangees.Add(new RowDefinition(GridLength.Auto));
        }

        grille.RowDefinitions = rangees;
    }
}
