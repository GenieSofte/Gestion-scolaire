using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;

namespace GenieSoft.Client.Controls;

/// <summary>
/// Comportement attaché posé sur un Grid par le sélecteur de style
/// "Grid.form-grid" (Resources/Utilitaires.axaml), pour le repli à une
/// colonne de .form-grid sous 640px (design-system.css:255-256).
///
/// Existe parce que Grid.ColumnDefinitions n'est PAS un AvaloniaProperty
/// (vérifié à la compilation : Avalonia refuse tout Setter de Style qui le
/// cible, message "ColumnDefinitions is not an AvaloniaProperty") — seules
/// RowSpacing/ColumnSpacing le sont. Un Style ne peut donc jamais poser les
/// colonnes elles-mêmes ; il ne peut poser qu'une AttachedProperty stylable
/// (EstActif, ci-dessous) qui, une fois vraie, prend la main en code pour
/// écrire ColumnDefinitions à la main et la tenir à jour à chaque
/// changement de largeur mesurée du Grid — c'est la traduction, en Avalonia,
/// de "lier la disposition du panneau à la largeur mesurée du conteneur"
/// que la tâche envisageait comme mécanisme de repli.
///
/// Le CSS, lui, profite de l'auto-flow de CSS Grid : en passant à une seule
/// colonne, chaque champ glisse tout seul sur sa propre ligne. Le Grid
/// d'Avalonia n'a pas d'auto-flow — Grid.Row/Grid.Column d'un enfant restent
/// ce qu'ils étaient tant que rien ne les change. Ce comportement mémorise
/// donc la position (Colonne, Rangée) d'origine de chaque enfant au premier
/// passage, puis :
///   - replié (moins de 640px) : réaffecte chaque enfant à la colonne 0, une
///     rangée par enfant, dans son ordre d'origine ;
///   - déplié : restaure la position mémorisée.
///
/// Le seuil de 640px est propre à cette grille — ce n'est PAS un des points
/// de rupture D3 du projet (1024/767, plan P3) — recopié tel quel depuis
/// design-system.css:256 (@media (max-width: 640px)).
///
/// Le câblage (mémoriser la disposition d'origine, s'abonner à
/// Visual.BoundsProperty) ne se fait qu'UNE FOIS par Grid, grâce à
/// GrillesCablees ci-dessous : l'unique consommateur actuel (le sélecteur de
/// style "Grid.form-grid") ne pose EstActif qu'une fois, donc ça ne changeait
/// rien en pratique, mais AddClassHandler se redéclenche à CHAQUE changement
/// de valeur de la propriété — si EstActif basculait un jour à l'exécution
/// (false puis true), la version sans garde ajoutait un abonnement
/// PropertyChanged de plus à chaque bascule (fuite : N abonnements après N
/// bascules, AppliquerColonnes rejoué N fois par changement de largeur) ET
/// re-mémorisait la disposition « d'origine » sur l'état déjà replié plutôt
/// que sur la vraie disposition initiale. Ni l'un ni l'autre n'est
/// acceptable même si rien ne le déclenche aujourd'hui — d'où la garde,
/// plutôt qu'un correctif reporté à un futur consommateur qui basculerait
/// EstActif. Pas de chemin de démontage pour EstActif=false : aucun
/// consommateur actuel n'en a besoin, et il n'y a rien à nettoyer tant que
/// le Grid lui-même n'est pas détruit (l'abonnement meurt avec lui).
/// </summary>
public static class GrilleFormulaire
{
    private const double SeuilReplisement = 640;

    public static readonly AttachedProperty<bool> EstActifProperty =
        AvaloniaProperty.RegisterAttached<Grid, bool>("EstActif", typeof(GrilleFormulaire));

    private static readonly ConditionalWeakTable<Grid, Dictionary<Control, (int Colonne, int Rangee)>>
        DispositionsOrigine = new();

    // Marque les Grid déjà câblés (disposition mémorisée + abonnement
    // Visual.BoundsProperty posé), pour que le passage à true de EstActif
    // ne le fasse qu'une seule fois par Grid — voir le paragraphe ci-dessus.
    private static readonly ConditionalWeakTable<Grid, object> GrillesCablees = new();

    static GrilleFormulaire()
    {
        EstActifProperty.Changed.AddClassHandler<Grid>((grille, _) =>
        {
            if (!GetEstActif(grille) || GrillesCablees.TryGetValue(grille, out var dejaCablee))
            {
                return;
            }

            GrillesCablees.Add(grille, grille);

            MemoriserDisposition(grille);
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

    private static void MemoriserDisposition(Grid grille)
    {
        var disposition = new Dictionary<Control, (int, int)>();
        foreach (var enfant in grille.Children)
        {
            if (enfant is Control controle)
            {
                disposition[controle] = (Grid.GetColumn(controle), Grid.GetRow(controle));
            }
        }

        DispositionsOrigine.AddOrUpdate(grille, disposition);
    }

    private static void AppliquerColonnes(Grid grille, double largeur)
    {
        var repliee = largeur < SeuilReplisement;
        var colonnesVoulues = repliee ? 1 : 2;
        // Évite de rejouer le repositionnement à chaque pixel de
        // redimensionnement quand l'état (replié / déplié) n'a pas changé.
        if (grille.ColumnDefinitions.Count == colonnesVoulues)
        {
            return;
        }

        grille.ColumnDefinitions = new ColumnDefinitions(repliee ? "*" : "*,*");

        if (!DispositionsOrigine.TryGetValue(grille, out var disposition))
        {
            return;
        }

        // RowDefinitions a le même problème que ColumnDefinitions : sans
        // rangée déclarée au-delà de la première, Grid.Row="1" (etc.) n'a
        // aucun effet — Grid rabat tout sur l'unique rangée implicite et les
        // enfants se superposent au lieu de s'empiler. Il faut donc déclarer
        // autant de rangées "Auto" que nécessaire, dans les deux sens.
        if (repliee)
        {
            var rangee = 0;
            foreach (var enfant in grille.Children)
            {
                if (enfant is not Control controle)
                {
                    continue;
                }

                Grid.SetColumn(controle, 0);
                Grid.SetRow(controle, rangee++);
            }

            grille.RowDefinitions = NRangeesAuto(rangee);
        }
        else
        {
            var rangeeMax = 0;
            foreach (var (controle, position) in disposition)
            {
                Grid.SetColumn(controle, position.Colonne);
                Grid.SetRow(controle, position.Rangee);
                rangeeMax = System.Math.Max(rangeeMax, position.Rangee);
            }

            grille.RowDefinitions = NRangeesAuto(rangeeMax + 1);
        }
    }

    private static RowDefinitions NRangeesAuto(int nombre)
    {
        var rangees = new RowDefinitions();
        for (var i = 0; i < nombre; i++)
        {
            rangees.Add(new RowDefinition(GridLength.Auto));
        }

        return rangees;
    }
}
