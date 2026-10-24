using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Client.Views.Modals;
using GenieSoft.Client.Views.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Codes de secours côté poste (mot de passe oublié, lot 2) : la carte de Paramètres › Sécurité, la modale de génération et la feuille A4.</summary>
[Collection("État applicatif statique séquentiel")]
public class CodesSecoursTests : IDisposable
{
    private static readonly string[] Serie =
        ["K7F3-9QMX-2RTA", "B2CD-EFGH-JKLM", "N3PQ-RSTU-VWXY", "Z4AB-CDEF-GHJK", "L5MN-PQRS-TUVW", "X6YZ-ABCD-EFGH", "J7KL-MNPQ-RSTU", "V8WX-YZAB-CDEF", "G9HJ-KLMN-PQRS", "T2UV-WXYZ-ABCD"];

    public CodesSecoursTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed class FauxService : IServiceCodesSecours
    {
        public EtatCodesSecoursApiDto Etat { get; set; } = new(0, null);
        public Exception? EchecGeneration { get; set; }
        public List<string> MotsDePasseRecus { get; } = [];
        public int Lectures { get; private set; }

        public Task<EtatCodesSecoursApiDto> ObtenirEtatAsync(CancellationToken ct)
        {
            Lectures++;
            return Task.FromResult(Etat);
        }

        public Task<CodesSecoursGeneresApiDto> GenererAsync(string motDePasseActuel, CancellationToken ct)
        {
            MotsDePasseRecus.Add(motDePasseActuel);
            if (EchecGeneration is { } e) return Task.FromException<CodesSecoursGeneresApiDto>(e);
            Etat = new EtatCodesSecoursApiDto(10, new DateTime(2026, 10, 24, 9, 0, 0, DateTimeKind.Utc));
            return Task.FromResult(new CodesSecoursGeneresApiDto(Serie, new DateTime(2026, 10, 24, 9, 0, 0, DateTimeKind.Utc)));
        }
    }

    private static void Administrateur() => SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Aïssata", [CodesPermission.UtilisateurModifier]);

    // ----- La carte -----

    [Fact]
    public async Task Sans_le_droit_la_carte_ne_lit_rien_et_renvoie_vers_l_administrateur()
    {
        SessionUtilisateur.Ouvrir("jeton", Guid.NewGuid(), "Enseignant", ["note.creer"]);
        var service = new FauxService();
        var carte = new CodesSecoursViewModel(service);

        await carte.ChargerAsync();

        Assert.False(carte.PeutGerer);
        Assert.Equal(0, service.Lectures);
    }

    [Theory]
    [InlineData(0, false, true, "Aucun code de secours.")]
    [InlineData(8, true, false, "Il vous reste 8 codes de secours sur 10")]
    [InlineData(2, true, true, "Il vous reste 2 codes de secours sur 10")]
    [InlineData(1, true, true, "Il vous reste 1 code de secours sur 10")]
    [InlineData(0, true, true, "Tous vos codes ont été utilisés")]
    public async Task La_carte_dit_ce_qui_reste_et_alerte_quand_il_en_reste_peu(int restants, bool serieExiste, bool alerte, string debut)
    {
        Administrateur();
        var service = new FauxService { Etat = new(restants, serieExiste ? new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc) : null) };
        var carte = new CodesSecoursViewModel(service);

        await carte.ChargerAsync();

        Assert.True(carte.PeutGerer);
        Assert.StartsWith(debut, carte.EtatTexte);
        Assert.Equal(alerte, carte.EstAlerte);
    }

    [Fact]
    public async Task Generer_ouvre_la_modale_avec_le_compte_puis_relit_l_etat_et_le_confirme()
    {
        Administrateur();
        var service = new FauxService();
        GenererCodesSecoursViewModel? ouverte = null;
        var carte = new CodesSecoursViewModel(service, async modale =>
        {
            ouverte = modale;
            modale.MotDePasseActuel = "MotDePasseAdmin-2026";
            await modale.GenererCommand.ExecuteAsync(null);
            modale.CodesRanges = true;
            return true;
        }) { Identifiant = "a.admin", NomEtablissement = "Lycée Dan Kassawa" };

        await carte.GenererCommand.ExecuteAsync(null);

        Assert.Equal("a.admin", ouverte!.Identifiant);
        Assert.Equal("Lycée Dan Kassawa", ouverte.NomEtablissement);
        Assert.Equal("Nouvelle série générée. Les anciens codes ne fonctionnent plus.", carte.MessageSucces);
        Assert.StartsWith("Il vous reste 10 codes", carte.EtatTexte);
    }

    // ----- La modale -----

    [Fact]
    public async Task La_modale_exige_le_mot_de_passe_puis_montre_les_dix_codes_numerotes()
    {
        var service = new FauxService();
        var modale = new GenererCodesSecoursViewModel(service, "a.admin");

        await modale.GenererCommand.ExecuteAsync(null);
        Assert.Equal("Saisissez votre mot de passe pour générer de nouveaux codes.", modale.ErreurMotDePasse);
        Assert.Empty(service.MotsDePasseRecus);

        modale.MotDePasseActuel = "MotDePasseAdmin-2026";
        await modale.GenererCommand.ExecuteAsync(null);

        Assert.True(modale.EstEtapeCodes);
        Assert.Equal(10, modale.Codes.Count);
        Assert.Equal(new LigneCodeSecours(1, "K7F3-9QMX-2RTA"), modale.Codes[0]);
        Assert.Equal(string.Empty, modale.MotDePasseActuel);
        Assert.Contains(" 1. K7F3-9QMX-2RTA", modale.TexteACopier);
        Assert.Contains("a.admin", modale.TexteACopier);
    }

    [Fact]
    public async Task Un_mot_de_passe_refuse_reste_sur_la_premiere_etape_avec_l_erreur_sous_le_champ()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService { EchecGeneration = new AppelApiEchoueException("Votre mot de passe est incorrect : aucun code n'a été généré.", 400) });
        modale.MotDePasseActuel = "faux";

        await modale.GenererCommand.ExecuteAsync(null);

        Assert.False(modale.EstEtapeCodes);
        Assert.Equal("Votre mot de passe est incorrect : aucun code n'a été généré.", modale.ErreurMotDePasse);
        Assert.Equal(string.Empty, modale.MotDePasseActuel);
    }

    [Fact]
    public async Task Hors_ligne_le_bandeau_le_dit()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService { EchecGeneration = new System.Net.Http.HttpRequestException("refusé") });
        modale.MotDePasseActuel = "MotDePasseAdmin-2026";

        await modale.GenererCommand.ExecuteAsync(null);

        Assert.Equal("Cette opération nécessite une connexion Internet. Vérifiez la connexion du poste, puis réessayez.", modale.MessageErreur);
    }

    /// <summary>Une fois les codes affichés, on ne ferme qu'après avoir coché « je les ai rangés » : sinon la série en place serait perdue.</summary>
    [Fact]
    public async Task Apres_generation_on_ne_peut_ni_annuler_ni_terminer_sans_avoir_range_les_codes()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService());
        var resultat = ServiceModal.Instance.OuvrirAsync(modale);
        try
        {
            modale.MotDePasseActuel = "MotDePasseAdmin-2026";
            await modale.GenererCommand.ExecuteAsync(null);

            modale.AnnulerCommand.Execute(null);
            Assert.False(resultat.IsCompleted);
            Assert.False(modale.TerminerCommand.CanExecute(null));

            modale.CodesRanges = true;
            modale.TerminerCommand.Execute(null);

            Assert.True(await resultat);
            Assert.Empty(modale.Codes);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif == modale) { modale.CodesRanges = true; modale.TerminerCommand.Execute(null); }
        }
    }

    // ----- Rendu -----

    [AvaloniaFact]
    public async Task La_feuille_A4_porte_le_compte_et_les_dix_codes()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService(), "a.admin", "Lycée Dan Kassawa") { MotDePasseActuel = "MotDePasseAdmin-2026" };
        await modale.GenererCommand.ExecuteAsync(null);
        var feuille = new FeuilleCodesSecoursView { DataContext = modale };
        var fenetre = new Window { Width = 900, Height = 1200, Content = feuille };
        fenetre.Show();
        try
        {
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();
            var textes = feuille.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? string.Concat(t.Inlines?.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text) ?? [])).ToList();

            Assert.Contains("Lycée Dan Kassawa", textes);
            Assert.Contains(textes, t => t.Contains("a.admin"));
            Assert.All(Serie, code => Assert.Contains(code, textes));
            Assert.Equal(794, feuille.Bounds.Width);
        }
        finally
        {
            fenetre.Close();
        }
    }

    [AvaloniaFact]
    public async Task La_modale_masque_le_mot_de_passe_puis_montre_les_codes_sur_un_ecran_etroit()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService());
        var vue = new GenererCodesSecoursView { DataContext = modale };
        var fenetre = new Window { Width = 380, Height = 900, Content = vue };
        fenetre.Show();
        try
        {
            modale.MotDePasseActuel = "Secret-2026";
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();
            Assert.Equal('•', vue.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible).PasswordChar);

            await modale.GenererCommand.ExecuteAsync(null);
            for (var i = 0; i < 3; i++) fenetre.UpdateLayout();

            var codesVisibles = vue.GetVisualDescendants().OfType<SelectableTextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Equal(Serie, codesVisibles);
            var carte = vue.GetVisualDescendants().OfType<Border>().First();
            Assert.True(carte.Bounds.Width <= 380, $"La modale déborde : {carte.Bounds.Width} px pour 380.");
        }
        finally
        {
            fenetre.Close();
        }
    }

    /// <summary>Le PDF enregistré ou imprimé est bien produit à partir de la feuille A4 (même moteur que les bulletins).</summary>
    [AvaloniaFact]
    public async Task La_feuille_devient_un_vrai_PDF()
    {
        var modale = new GenererCodesSecoursViewModel(new FauxService(), "a.admin", "Lycée Dan Kassawa") { MotDePasseActuel = "MotDePasseAdmin-2026" };
        await modale.GenererCommand.ExecuteAsync(null);
        var hote = new Canvas { Width = 0, Height = 0 };
        var fenetre = new Window { Width = 400, Height = 300, Content = hote };
        fenetre.Show();
        try
        {
            using var pdf = new System.IO.MemoryStream();
            await GenieSoft.Client.Views.Documents.GenerateurPdfBulletins.EcrirePagesAsync(
                hote, [() => new FeuilleCodesSecoursView { DataContext = modale }], pdf, "Codes de secours GénieSchool");

            var octets = pdf.ToArray();
            Assert.True(octets.Length > 1000, $"PDF de {octets.Length} octets seulement.");
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(octets, 0, 4));
        }
        finally
        {
            fenetre.Close();
        }
    }
}
