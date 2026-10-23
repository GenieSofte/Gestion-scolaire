using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using GenieSoft.Client.ViewModels.Documents;

namespace GenieSoft.Client.Views.Documents;

/// <summary>Écrit dans un <see cref="TextBlock"/> une phrase faite de morceaux, dont certains en gras (le nom de l'élève, son matricule, sa classe dans
/// le certificat de scolarité : RAPPORT.md §124). Avalonia ne sait pas lier directement les <c>Inlines</c> d'un TextBlock : cette propriété attachée
/// les reconstruit chaque fois que la liste change.</summary>
public static class SegmentsTexte
{
    public static readonly AttachedProperty<IReadOnlyList<SegmentTexte>?> SegmentsProperty =
        AvaloniaProperty.RegisterAttached<TextBlock, IReadOnlyList<SegmentTexte>?>("Segments", typeof(SegmentsTexte));

    static SegmentsTexte() =>
        SegmentsProperty.Changed.AddClassHandler<TextBlock>((texte, e) => Reconstruire(texte, e.NewValue as IReadOnlyList<SegmentTexte>));

    public static IReadOnlyList<SegmentTexte>? GetSegments(TextBlock texte) => texte.GetValue(SegmentsProperty);

    public static void SetSegments(TextBlock texte, IReadOnlyList<SegmentTexte>? segments) => texte.SetValue(SegmentsProperty, segments);

    private static void Reconstruire(TextBlock texte, IReadOnlyList<SegmentTexte>? segments)
    {
        texte.Inlines ??= [];
        texte.Inlines.Clear();
        if (segments is null) return;

        foreach (var segment in segments)
        {
            var morceau = new Run(segment.Texte);
            if (segment.Gras) morceau.FontWeight = FontWeight.Bold;
            texte.Inlines.Add(morceau);
        }
    }
}
