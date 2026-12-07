using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using GenieSoft.Client;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels;
using GenieSoft.Client.Views;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.GuideCaptures;

/// <summary>Produit les captures annotées du guide d'utilisation : la vraie application, sans fenêtre, sur une COPIE de la base de
/// démonstration du poste (jamais l'originale), serveur injoignable (rien n'est synchronisé). Usage :
/// GuideCaptures &lt;dossier-de-sortie&gt; [--inventaire] [capture...]. --inventaire liste les textes visibles (pour écrire les repères).</summary>
public static class Program
{
    public const int Hauteur = 900, Echelle = 2;
    // Vérification des petites largeurs et du thème sombre (pas pour le manuel) : GENIESOFT_CAPTURE_LARGEUR=900 GENIESOFT_CAPTURE_SOMBRE=1
    public static readonly int Largeur = int.TryParse(Environment.GetEnvironmentVariable("GENIESOFT_CAPTURE_LARGEUR"), out var l) ? l : 1440;

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public static int Main(string[] args)
    {
        string? Option(string nom) => Array.IndexOf(args, nom) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        if (args.Contains("--preparer")) return Preparer(Option("--preparer")!, Option("--serveur")!, Guid.Parse(Option("--ecole")!),
            Option("--utilisateur")!, Option("--mot-de-passe")!);

        var poste = Option("--poste");
        if (args.Length == 0 || poste is null)
        {
            Console.Error.WriteLine("Usage : GuideCaptures <dossier-de-sortie> --poste <dossier-poste> [--inventaire] [capture...]");
            Console.Error.WriteLine("        GuideCaptures --preparer <dossier-poste> --serveur <url> --ecole <guid> --utilisateur <nom> --mot-de-passe <mdp>");
            return 2;
        }
        var sortie = Path.GetFullPath(args[0]);
        var inventaire = args.Contains("--inventaire");
        var valeursOptions = new HashSet<string?> { poste };
        var seulement = args.Skip(1).Where(a => !a.StartsWith("--") && !valeursOptions.Contains(a)).ToHashSet();
        Directory.CreateDirectory(sortie);
        UtiliserCopieDuPoste(Path.GetFullPath(poste));

        using var session = HeadlessUnitTestSession.StartNew(typeof(Program));
        var echecs = session.Dispatch(async () =>
        {
            if (Environment.GetEnvironmentVariable("GENIESOFT_CAPTURE_SOMBRE") == "1")
                Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
            OuvrirSessionAdministrateur();
            var liste = new List<string>();
            foreach (var capture in Scenarios.Tous.Where(c => seulement.Count == 0 || seulement.Contains(c.Fichier)))
            {
                try { await Produire(capture, sortie, inventaire); Console.WriteLine($"ok  {capture.Fichier}"); }
                catch (Exception ex) { liste.Add(capture.Fichier); Console.Error.WriteLine($"ÉCHEC {capture.Fichier} : {ex.Message}"); }
            }
            return liste;
        }, CancellationToken.None).GetAwaiter().GetResult();
        return echecs.Count == 0 ? 0 : 1;
    }

    /// <summary>Crée un poste neuf rattaché à l'école de démonstration et y télécharge ses données par la synchronisation normale
    /// (scripts/seed-demo-complet.sh sur l'Api de développement). À faire une fois, puis à chaque nouvelle version des données.</summary>
    private static int Preparer(string dossierPoste, string serveur, Guid ecole, string utilisateur, string motDePasse)
    {
        dossierPoste = Path.GetFullPath(dossierPoste);
        if (Directory.Exists(dossierPoste)) Directory.Delete(dossierPoste, true);
        Directory.CreateDirectory(Path.Combine(dossierPoste, "GenieSoft"));
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", dossierPoste);
        ConfigurationClient.EnregistrerRattachement(DossierDonneesLocal.Resoudre(), ecole);
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = serveur, EtablissementId = ecole });

        using var session = HeadlessUnitTestSession.StartNew(typeof(Program));
        return session.Dispatch(async () =>
        {
            await new ServiceAuthentification().SeConnecterAsync(utilisateur, motDePasse, CancellationToken.None);
            var synchro = new ServiceSynchronisationArrierePlan(TimeSpan.FromHours(1));
            var precedent = -1;
            for (var cycle = 1; cycle <= 30; cycle++)
            {
                await synchro.SynchroniserMaintenantAsync(CancellationToken.None);
                await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
                var total = contexte.ChangementsSortants.Count() + contexte.Eleves.Count() + contexte.Paiements.Count() + contexte.Notes.Count();
                Console.WriteLine($"cycle {cycle} : erreur {synchro.DerniereErreur ?? "aucune"} ; élèves {contexte.Eleves.Count()}, paiements {contexte.Paiements.Count()}, notes {contexte.Notes.Count()}");
                if (total == precedent) break;
                precedent = total;
            }
            return 0;
        }, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>Copie le poste préparé dans un dossier temporaire et y redirige l'application (XDG_DATA_HOME, Linux) ; serveur
    /// injoignable : rien n'est synchronisé pendant les captures.</summary>
    private static void UtiliserCopieDuPoste(string dossierPoste)
    {
        var source = Path.Combine(dossierPoste, "GenieSoft");
        if (!File.Exists(Path.Combine(source, "geniesoft-local.db")))
            throw new InvalidOperationException($"Poste préparé introuvable dans {dossierPoste} : lancer d'abord --preparer.");
        var racine = Path.Combine(Path.GetTempPath(), "geniesoft-guide-" + Environment.ProcessId);
        CopierDossier(source, Path.Combine(racine, "GenieSoft"));
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(racine, true); } catch (IOException) { } };
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", racine);

        var ecole = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "poste.json"))).RootElement.GetProperty("EtablissementId").GetGuid();
        ConfigurationClient.DefinirPourLesTests(new ConfigurationClient { ApiBaseUrl = "http://127.0.0.1:9", EtablissementId = ecole });
    }

    private static void CopierDossier(string source, string cible)
    {
        Directory.CreateDirectory(cible);
        foreach (var f in Directory.GetFiles(source)) File.Copy(f, Path.Combine(cible, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(source)) CopierDossier(d, Path.Combine(cible, Path.GetFileName(d)));
    }

    private static void OuvrirSessionAdministrateur()
    {
        var ecole = ConfigurationClient.Actuelle.EtablissementId;
        using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var utilisateurs = contexte.Utilisateurs.AsNoTracking().Where(u => u.EtablissementId == ecole && u.Actif).ToList();
        var admin = utilisateurs.FirstOrDefault(u => u.NomUtilisateur == "admin") ?? utilisateurs.OrderBy(u => u.DateCreation).First();
        // Toutes les permissions connues du poste : l'administrateur voit chaque écran et chaque bouton.
        var permissions = contexte.Permissions.AsNoTracking().AsEnumerable().Select(p => p.Code)
            .Concat(typeof(CodesPermission).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!))
            .Distinct().ToList();
        SessionUtilisateur.Ouvrir(null, admin.Id, admin.NomComplet, permissions, roleAffiche: "Administrateur");
        EtatSynchronisation.EnregistrerReussite(DateTime.UtcNow.AddMinutes(-2)); // l'indicateur montre un poste à jour, pas « Jamais synchronisé »
    }

    private static async Task Produire(Capture capture, string sortie, bool inventaire)
    {
        var vm = new MainViewModel();
        var fenetre = new Window
        {
            Width = Largeur, Height = Hauteur,
            Content = new MainView { DataContext = vm },
        };
        fenetre.Show();
        vm.EcranSelectionne = vm.Ecrans.First(e => e.Nom == capture.Ecran);
        await Attendre(fenetre);
        foreach (var action in capture.Actions)
        {
            await action(new ContexteCapture(fenetre, vm));
            await Attendre(fenetre);
        }

        if (inventaire) Inventorier(fenetre, capture.Fichier);

        var cadres = new List<(int Numero, Rect Cadre)>();
        foreach (var (numero, repere) in capture.Reperes)
            cadres.Add((numero, Reperes.Trouver(fenetre, repere)
                ?? throw new InvalidOperationException($"repère {numero} « {repere} » introuvable à l'écran (l'écran a changé : mettre à jour Scenarios.cs)")));

        var image = Annotations.Dessiner(Rendre(fenetre), cadres);
        image.Save(Path.Combine(sortie, capture.Fichier + ".png"));
        foreach (var (nom, numeros) in capture.Zooms)
        {
            var zone = cadres.Where(c => numeros.Contains(c.Numero)).Select(c => c.Cadre).Aggregate((a, b) => a.Union(b)).Inflate(28);
            Recadrer(image, zone).Save(Path.Combine(sortie, $"{capture.Fichier}-{nom}.png"));
        }
        fenetre.Close();
    }

    /// <summary>Laisse les chargements asynchrones (base locale) et la mise en page se terminer.</summary>
    private static async Task Attendre(Window fenetre)
    {
        for (var i = 0; i < 40; i++)
        {
            await Task.Delay(50);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        }
        fenetre.UpdateLayout();
    }

    private static RenderTargetBitmap Rendre(Window fenetre)
    {
        var image = new RenderTargetBitmap(new PixelSize(Largeur * Echelle, Hauteur * Echelle), new Vector(96 * Echelle, 96 * Echelle));
        image.Render(fenetre);
        return image;
    }

    private static RenderTargetBitmap Recadrer(Bitmap image, Rect zone)
    {
        zone = zone.Intersect(new Rect(0, 0, Largeur, Hauteur));
        var recadree = new RenderTargetBitmap(new PixelSize((int)(zone.Width * Echelle), (int)(zone.Height * Echelle)), new Vector(96 * Echelle, 96 * Echelle));
        using (var dc = recadree.CreateDrawingContext())
            dc.DrawImage(image, new Rect(zone.X * Echelle, zone.Y * Echelle, zone.Width * Echelle, zone.Height * Echelle), new Rect(0, 0, zone.Width, zone.Height));
        return recadree;
    }

    private static void Inventorier(Window fenetre, string nom)
    {
        Console.WriteLine($"--- {nom}");
        foreach (var c in fenetre.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible))
        {
            var texte = c switch
            {
                TextBlock t => t.Text,
                TextBox t => "[champ] " + (t.PlaceholderText ?? t.Name),
                _ when !string.IsNullOrEmpty(c.Name) => "[nom] " + c.Name,
                _ => null,
            };
            if (string.IsNullOrWhiteSpace(texte)) continue;
            if (c.TranslatePoint(new Point(0, 0), fenetre) is { } q && q.X >= 0 && q.Y >= 0 && q.X < Largeur && q.Y < Hauteur)
                Console.WriteLine($"  {q.X,5:0} {q.Y,5:0}  {c.GetType().Name,-14} {texte}");
        }
    }
}

public sealed record ContexteCapture(Window Fenetre, MainViewModel Vm);

/// <summary>Une capture du guide : l'écran ouvert, les gestes faits avant la photo, les repères numérotés (retrouvés à l'écran) et
/// les zooms (recadrages autour de certains repères, enregistrés à part).</summary>
public sealed record Capture(
    string Fichier, string Ecran, IReadOnlyList<(int, string)> Reperes,
    IReadOnlyList<Func<ContexteCapture, Task>>? ActionsAvant = null,
    IReadOnlyList<(string Nom, int[] Numeros)>? ZoomsDemandes = null)
{
    public IReadOnlyList<Func<ContexteCapture, Task>> Actions => ActionsAvant ?? [];
    public IReadOnlyList<(string Nom, int[] Numeros)> Zooms => ZoomsDemandes ?? [];
}

/// <summary>Retrouve un élément à l'écran. Repères : « texte:Nouvel élève » (bouton, onglet ou libellé portant ce texte),
/// « champ:Rechercher… » (zone de saisie par son texte d'aide), « nom:ListeEleves » (x:Name), « debut:4 champs » (texte qui commence ainsi), « carte:Alertes » (la carte entière), « libelle:Awa » (le texte seul, sans son bouton ni sa ligne), suffixe « #2 » pour la 2e occurrence.</summary>
public static class Reperes
{
    public static Rect? Trouver(Window fenetre, string repere)
    {
        if (repere.Contains('+'))
        {
            var parties = repere.Split('+').Select(r => Trouver(fenetre, r)).ToList();
            return parties.Any(p => p is null) ? null : parties.Select(p => p!.Value).Aggregate((a, b) => a.Union(b));
        }
        var rang = 0;
        var diese = repere.LastIndexOf('#');
        if (diese > 0 && int.TryParse(repere[(diese + 1)..], out var r)) { rang = r - 1; repere = repere[..diese]; }
        var deuxPoints = repere.IndexOf(':');
        var (genre, valeur) = (repere[..deuxPoints], repere[(deuxPoints + 1)..]);

        var visibles = fenetre.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0);
        IEnumerable<Control> candidats = genre switch
        {
            "nom" => visibles.Where(c => c.Name == valeur),
            "champ" => visibles.OfType<TextBox>().Where(t => t.PlaceholderText == valeur),
            "texte" => visibles.OfType<TextBlock>().Where(t => t.Text == valeur).Select(Englobant),
            "libelle" => visibles.OfType<TextBlock>().Where(t => t.Text == valeur),
            "debut" => visibles.OfType<TextBlock>().Where(t => t.Text?.StartsWith(valeur, StringComparison.Ordinal) == true).Select(Englobant),
            "carte" => visibles.OfType<TextBlock>().Where(t => t.Text == valeur).Select(Carte),
            _ => throw new ArgumentException($"genre de repère inconnu : {genre}"),
        };
        return candidats.Distinct().Select(c => Cadre(c, fenetre))
            .Where(k => k is { } x && x.X >= 0 && x.Y >= 0 && x.Right <= Program.Largeur + 1 && x.Bottom <= Program.Hauteur + 1)
            .Skip(rang).FirstOrDefault();
    }

    /// <summary>Le libellé d'un bouton désigne le bouton entier.</summary>
    private static Control Englobant(Control c) =>
        c.GetVisualAncestors().OfType<Control>().TakeWhile(a => a is not ItemsControl and not Window)
            .FirstOrDefault(a => a is Button or ToggleButton or ListBoxItem or TabItem or ComboBox) ?? c;

    /// <summary>La carte (fond blanc à coins arrondis) qui contient ce titre.</summary>
    private static Control Carte(Control c) =>
        c.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Background is not null && b.CornerRadius.TopLeft > 0 && b.Bounds.Width >= 240) ?? c;

    /// <summary>Un libellé seul est encadré à la longueur de son texte, pas à la largeur de sa colonne.</summary>
    private static Rect? Cadre(Control c, Window fenetre) =>
        c.TranslatePoint(new Point(0, 0), fenetre) is { } p
            ? new Rect(p, c is TextBlock t ? new Size(Math.Min(c.Bounds.Width, t.TextLayout.WidthIncludingTrailingWhitespace + 2), c.Bounds.Height) : c.Bounds.Size)
            : null;
}

/// <summary>Encadré miel et pastille numérotée vert profond, aux couleurs de GénieSchool (design-system.md), dessinés sur l'image
/// déjà rendue : rien n'est ajouté à l'écran lui-même.</summary>
public static class Annotations
{
    private static readonly Color Miel = Color.Parse("#D9A43B");
    private static readonly IBrush Encre = new SolidColorBrush(Color.Parse("#1E4636"));
    private static readonly Typeface Police = new("Public Sans", FontStyle.Normal, FontWeight.Bold);

    public static RenderTargetBitmap Dessiner(Bitmap ecran, IReadOnlyList<(int Numero, Rect Cadre)> cadres)
    {
        var image = new RenderTargetBitmap(ecran.PixelSize, ecran.Dpi);
        using var dc = image.CreateDrawingContext();
        dc.DrawImage(ecran, new Rect(0, 0, ecran.PixelSize.Width, ecran.PixelSize.Height), new Rect(0, 0, Program.Largeur, Program.Hauteur));
        var trait = new Pen(new SolidColorBrush(Miel), 2.5);
        foreach (var (_, cadre) in cadres)
            dc.DrawRectangle(new SolidColorBrush(Miel, 0.08), trait, cadre.Inflate(4), 8, 8);

        const double r = 13;
        foreach (var (numero, cadre) in cadres)
        {
            var centre = new Point(Math.Clamp(cadre.X - 4, r + 3, Program.Largeur - r - 3), Math.Clamp(cadre.Y - 4, r + 3, Program.Hauteur - r - 3));
            dc.DrawEllipse(new SolidColorBrush(Colors.Black, 0.22), null, centre + new Point(0, 1.5), r + 1, r + 1);
            dc.DrawEllipse(Encre, new Pen(Brushes.White, 2), centre, r, r);
            var texte = new FormattedText(numero.ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                Police, 13, Brushes.White);
            dc.DrawText(texte, centre - new Point(texte.Width / 2, texte.Height / 2));
        }
        return image;
    }
}
