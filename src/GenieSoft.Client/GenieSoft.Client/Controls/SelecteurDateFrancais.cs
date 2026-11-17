using System.Linq;
using Avalonia;
using Avalonia.VisualTree;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace GenieSoft.Client.Controls;

/// <summary>Le DatePicker d'Avalonia écrit « day / month / year » en dur quand aucune date n'est choisie (aucune propriété pour le
/// changer) : on remplace ces trois textes par « jour / mois / année » dans tous les écrans, après chaque mise à jour du contrôle.</summary>
public static class SelecteurDateFrancais
{
    private static readonly (string Partie, string Texte)[] Textes =
        [("PART_DayTextBlock", "jour"), ("PART_MonthTextBlock", "mois"), ("PART_YearTextBlock", "année")];

    public static void Activer()
    {
        DatePicker.TemplateAppliedEvent.AddClassHandler<DatePicker>((picker, _) => Traduire(picker), RoutingStrategies.Direct);
        DatePicker.SelectedDateProperty.Changed.AddClassHandler<DatePicker>((picker, _) => Traduire(picker));
    }

    /// <summary>Posté après le traitement d'Avalonia, qui réécrit ses textes anglais à l'application du modèle et à chaque changement.</summary>
    private static void Traduire(DatePicker picker) => Dispatcher.UIThread.Post(() =>
    {
        if (picker.SelectedDate is not null) return;
        foreach (var (partie, texte) in Textes)
            if (picker.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == partie) is { } bloc)
                bloc.Text = texte;
    });
}
