using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;

namespace GenieSoft.Client.Controls;

/// <summary>Variante de la marque : <see cref="Auto"/> suit le thème, les deux autres sont imposées par le fond.</summary>
public enum VarianteMarque
{
    /// <summary>Couleur en thème clair, inversée en thème sombre. Pour les surfaces qui changent avec le thème.</summary>
    Auto,

    /// <summary>Vert foncé et jaune : pour un fond clair.</summary>
    Couleur,

    /// <summary>Blanc cassé et jaune : pour un fond vert ou sombre (barre latérale, panneau de connexion).</summary>
    Inversee,
}

/// <summary>
/// Marque GénieSchool (le « G » et son accent jaune), à la place des anciennes pastilles « G » en texte.
/// Un seul contrôle pour tous les écrans : la taille, la netteté et le choix de la variante ne divergent plus d'un endroit à l'autre.
///
/// Le logo d'origine est en vert foncé : il disparaît sur le vert (#1E4636) de la barre latérale et du panneau de connexion,
/// d'où la variante inversée (générée par scripts/generer-marque.py depuis PLAN/Logo/genieschool.png).
/// </summary>
public class MarqueGenieSchool : Image
{
    public static readonly StyledProperty<VarianteMarque> VarianteProperty =
        AvaloniaProperty.Register<MarqueGenieSchool, VarianteMarque>(nameof(Variante));

    /// <summary>Côté en pixels (la marque est carrée). Défaut 32 = jeton BrandMark.</summary>
    public static readonly StyledProperty<double> TailleProperty =
        AvaloniaProperty.Register<MarqueGenieSchool, double>(nameof(Taille), defaultValue: 32d);

    private static readonly Uri DossierMarque = new("avares://GenieSoft.Client/Assets/Marque/");

    // Un bitmap est lié au moteur de rendu de l'application qui l'a créé : on le recharge si l'application change (sessions de test successives).
    private static (Application? Application, Bitmap? Couleur, Bitmap? Inversee) _cache;

    static MarqueGenieSchool()
    {
        VarianteProperty.Changed.AddClassHandler<MarqueGenieSchool>((marque, _) => marque.Actualiser());
        TailleProperty.Changed.AddClassHandler<MarqueGenieSchool>((marque, _) => marque.Actualiser());
    }

    public MarqueGenieSchool()
    {
        Stretch = Stretch.Uniform;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);
        AutomationProperties.SetName(this, "GénieSchool");
        Actualiser();
    }

    public VarianteMarque Variante
    {
        get => GetValue(VarianteProperty);
        set => SetValue(VarianteProperty, value);
    }

    public double Taille
    {
        get => GetValue(TailleProperty);
        set => SetValue(TailleProperty, value);
    }

    /// <summary>La variante réellement affichée (celle imposée, ou celle que le thème courant demande).</summary>
    public VarianteMarque VarianteEffective => Variante != VarianteMarque.Auto
        ? Variante
        : ActualThemeVariant == ThemeVariant.Dark ? VarianteMarque.Inversee : VarianteMarque.Couleur;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += SurChangementDeTheme;
        Actualiser();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ActualThemeVariantChanged -= SurChangementDeTheme;
        base.OnDetachedFromVisualTree(e);
    }

    private void SurChangementDeTheme(object? expediteur, EventArgs e) => Actualiser();

    private void Actualiser()
    {
        Width = Taille;
        Height = Taille;
        Source = Charger(VarianteEffective);
    }

    private static Bitmap Charger(VarianteMarque variante)
    {
        if (!ReferenceEquals(_cache.Application, Application.Current))
        {
            _cache = (Application.Current, null, null);
        }

        if (variante == VarianteMarque.Inversee)
        {
            return _cache.Inversee ??= Ouvrir("marque-inversee.png");
        }

        return _cache.Couleur ??= Ouvrir("marque-couleur.png");
    }

    private static Bitmap Ouvrir(string fichier)
    {
        using var flux = AssetLoader.Open(new Uri(DossierMarque, fichier));
        return new Bitmap(flux);
    }
}
