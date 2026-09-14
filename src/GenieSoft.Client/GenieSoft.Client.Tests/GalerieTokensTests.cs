using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Animation.Easings;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.Views;
using Xunit;

namespace GenieSoft.Client.Tests;

public class GalerieTokensTests
{
    // Les images produites servent à la vérification visuelle humaine.
    private static string DossierSortie()
    {
        var dossier = Path.Combine(Path.GetTempPath(), "geniesoft-galerie");
        Directory.CreateDirectory(dossier);
        return dossier;
    }

    [AvaloniaFact]
    public void LaGalerieListeTousLesTokensDeCouleur()
    {
        var vm = new GalerieTokensViewModel();

        // 30 pinceaux sémantiques + 8 valeurs figées (2 de marque auth
        // + 6 nuances du sélecteur de thème) = 38
        Assert.Equal(38, vm.Couleurs.Count);
        Assert.Contains(vm.Couleurs, c => c.Nom == "PaperBrush");
        Assert.Contains(vm.Couleurs, c => c.Nom == "AuthBrandBgBrush");
    }

    // Dix pas depuis la tâche 2b (Space5, jusque-là absent de tokens.css
    // mais employé sans lui par .role-grid — voir Dimensions.axaml).
    [AvaloniaFact]
    public void LaGalerieListeLesDixPasDEspacement()
    {
        var vm = new GalerieTokensViewModel();
        Assert.Equal(10, vm.Espacements.Count);
    }

    [AvaloniaFact]
    public void LaGalerieListeLesCinquanteSeptIcones()
    {
        var vm = new GalerieTokensViewModel();
        Assert.Equal(57, vm.Icones.Count);
    }

    /// <summary>
    /// Les listes de la galerie sont une copie manuscrite des noms de
    /// ressources ; rien ne les reliait aux dictionnaires réels. Or les
    /// convertisseurs échouent en silence — RessourceEnPinceau rend null
    /// (pastille transparente), RessourceEnLargeur rend 0 (barre invisible),
    /// RessourceEnGeometrie rend null (vignette vide) — et l'assertion
    /// d'export NombreDeCouleurs > 100 passe malgré tout. Un nom mal
    /// orthographié se serait donc livré sans que rien n'échoue.
    ///
    /// TryGetResource AVEC la variante, jamais TryFindResource : ce dernier
    /// renvoie false en silence pour une ressource portée par un
    /// ThemeDictionary, ce qui aurait fait échouer ce test sur les 38
    /// pinceaux au lieu de contrôler quoi que ce soit.
    /// </summary>
    private static object ResolueOuEchec(string cle, ThemeVariant variante)
    {
        Assert.True(Application.Current!.TryGetResource(cle, variante, out var valeur),
            $"La galerie liste « {cle} », qui n'existe dans aucun dictionnaire de ressources " +
            $"pour la variante {variante}. Le convertisseur rendrait une vignette vide sans " +
            "que rien n'échoue.");
        return valeur!;
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ChaqueNomDeCouleurDeLaGalerieSeResoutEnPinceau(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        Assert.NotEmpty(vm.Couleurs);
        foreach (var entree in vm.Couleurs)
        {
            Assert.IsAssignableFrom<IBrush>(ResolueOuEchec(entree.Nom, variante));
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ChaqueNomDEspacementDeLaGalerieSeResoutEnDouble(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        Assert.NotEmpty(vm.Espacements);
        foreach (var entree in vm.Espacements)
        {
            Assert.IsType<double>(ResolueOuEchec(entree.Nom, variante));
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ChaqueNomDIconeDeLaGalerieSeResoutEnGeometrie(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        Assert.NotEmpty(vm.Icones);
        foreach (var cle in vm.Icones)
        {
            Assert.IsAssignableFrom<Geometry>(ResolueOuEchec(cle, variante));
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ChaqueNomDeDimensionDeLaGalerieSeResoutEnDouble(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        Assert.NotEmpty(vm.Dimensions);
        foreach (var entree in vm.Dimensions)
        {
            var valeur = ResolueOuEchec(entree.Nom, variante);
            Assert.IsType<double>(valeur);
            var attendu = (double)valeur;
            Assert.Equal($"{attendu.ToString("0.##", CultureInfo.InvariantCulture)} px", entree.Description);
        }
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void ChaqueNomDeMouvementDeLaGalerieSeResout(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        Assert.NotEmpty(vm.Mouvements);
        foreach (var entree in vm.Mouvements)
        {
            var valeur = ResolueOuEchec(entree.Nom, variante);
            Assert.True(valeur is TimeSpan or Easing,
                $"« {entree.Nom} » n'est ni une durée ni une courbe : {valeur.GetType().Name}.");

            var attendu = valeur switch
            {
                TimeSpan duree => $"{duree.TotalMilliseconds.ToString("0.##", CultureInfo.InvariantCulture)} ms",
                SplineEasing spline => "cubic-bezier(" +
                    $"{spline.X1.ToString("0.##", CultureInfo.InvariantCulture)}, " +
                    $"{spline.Y1.ToString("0.##", CultureInfo.InvariantCulture)}, " +
                    $"{spline.X2.ToString("0.##", CultureInfo.InvariantCulture)}, " +
                    $"{spline.Y2.ToString("0.##", CultureInfo.InvariantCulture)})",
                _ => throw new NotSupportedException(
                    $"« {entree.Nom} » résout en {valeur.GetType().Name}, non reconnu pour comparaison."),
            };
            Assert.Equal(attendu, entree.Description);
        }
    }

    private static IEnumerable<string> ClesDe(string fichier)
    {
        var dictionnaire = (ResourceDictionary)AvaloniaXamlLoader.Load(
            new Uri($"avares://GenieSoft.Client/Resources/{fichier}"));
        return dictionnaire.Keys.Select(c => (string)c);
    }

    /// <summary>
    /// Le spec §9 veut une galerie qui montre CHAQUE token : c'est ainsi qu'on
    /// attrape une valeur fausse avant qu'elle soit dans 37 fichiers. Le test
    /// confronte donc la galerie au dictionnaire lui-même, dans les deux sens —
    /// un token ajouté à Dimensions.axaml sans section d'affichage échoue ici,
    /// comme une entrée de galerie sans ressource derrière.
    ///
    /// Les 5 rayons sont hors du compte : ce sont des CornerRadius, pas des
    /// double, et la section « Rayons » les rend déjà en surfaces.
    /// </summary>
    [AvaloniaFact]
    public void LaGalerieMontreChaqueDimensionDeDimensionsAxaml()
    {
        var vm = new GalerieTokensViewModel(ThemeVariant.Light);
        var affichees = vm.Espacements.Concat(vm.Dimensions).Select(e => e.Nom).ToHashSet();

        var attendues = ClesDe("Dimensions.axaml")
            .Where(c => Application.Current!.TryGetResource(c, ThemeVariant.Light, out var v) && v is double)
            .ToHashSet();

        Assert.Equal(attendues.OrderBy(c => c), affichees.OrderBy(c => c));
    }

    [AvaloniaFact]
    public void LaGalerieMontreChaqueTokenDeMotionAxaml()
    {
        var vm = new GalerieTokensViewModel(ThemeVariant.Light);
        var affiches = vm.Mouvements.Select(e => e.Nom).ToHashSet();

        Assert.Equal(ClesDe("Motion.axaml").OrderBy(c => c), affiches.OrderBy(c => c));
    }

    // tokens.css documente, pour --ink-muted, un ratio de 5.42:1 (AA) dans le
    // bloc clair et de 6.74:1 (AAA) dans :root[data-theme="dark"] — la
    // mention de conformité change, pas seulement le chiffre. Une galerie qui
    // afficherait le ratio clair dans son export sombre mentirait sur
    // l'audit d'accessibilité plutôt que de simplement l'omettre.
    [AvaloniaTheory]
    [InlineData("Light", "Texte atténué — 5.42:1 sur --paper — AA")]
    [InlineData("Dark", "Texte atténué — 6.74:1 sur --paper — AAA")]
    public void LeRatioWcagDInkMutedSuitLeThemeActif(string nomVariante, string descriptionAttendue)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        var vm = new GalerieTokensViewModel(variante);

        var entree = vm.Couleurs.Single(c => c.Nom == "InkMutedBrush");
        Assert.Equal(descriptionAttendue, entree.Description);
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void LaGalerieSExporteEnImage(string nomVariante)
    {
        var variante = nomVariante == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        Application.Current!.RequestedThemeVariant = variante;

        // La galerie dépasse largement 1600px de haut (couleurs, typo,
        // rayons, ombres, espacements, 57 icônes). Une Height fixe ne
        // capturerait que le viewport de la ScrollViewer et couperait tout
        // le bas de la page. SizeToContent ne convient pas non plus : en
        // hôte headless, la fenêtre est plafonnée à la taille de l'écran
        // virtuel (1080px de haut), ce qui recoupe la galerie ailleurs.
        // On mesure donc la hauteur réelle du contenu à 1280px de large,
        // puis on rouvre la fenêtre à cette hauteur exacte — ainsi aucune
        // section n'est coupée, quel que soit le nombre de tokens ajoutés
        // plus tard.
        // Variante passée explicitement au ViewModel (plutôt que le
        // constructeur sans argument, qui lit Application.Current.ActualThemeVariant)
        // pour garantir que les ratios WCAG affichés correspondent
        // exactement au thème peint dans cette fenêtre, sans dépendre d'un
        // état ambiant susceptible de ne pas encore avoir propagé.
        var vue = new GalerieTokensView { DataContext = new GalerieTokensViewModel(variante) };
        var fenetre = new Window { Width = 1280, Height = 100, Content = vue };
        fenetre.Show();
        var defileur = (ScrollViewer)vue.Content!;
        var contenu = (Control)defileur.Content!;
        var hauteurContenu = contenu.DesiredSize.Height + defileur.Padding.Top + defileur.Padding.Bottom;
        fenetre.Height = hauteurContenu;

        var image = fenetre.CaptureRenderedFrame();
        Assert.NotNull(image);

        // 34 pastilles de couleur, du texte antialiasé et 57 icônes : une
        // galerie réellement rendue dépasse largement la centaine de teintes.
        Assert.True(CaptureHeadless.NombreDeCouleurs(image!) > 100,
            $"L'export {nomVariante} n'a pas rendu la galerie : trop peu de couleurs distinctes.");

        var chemin = Path.Combine(DossierSortie(), $"galerie-tokens-{nomVariante.ToLowerInvariant()}.png");
        image!.Save(chemin, new PngBitmapEncoderOptions());
        Assert.True(new FileInfo(chemin).Length > 0, "Aucun PNG écrit sur le disque.");
    }
}
