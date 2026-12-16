using System.Net;
using GenieSoft.Api.Services;
using GenieSoft.Application.CartesScolaires.Queries.VerifierCartePublique;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Configurations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Api.Tests;

/// <summary>La page publique ouverte par le QR d'une carte (RAPPORT.md §232) : sans compte, sans cache, sans script.</summary>
[Collection("Api")]
public class VerificationCarteControllerTests
{
    private static readonly DateTime Verifiee = new(2026, 12, 16, 10, 42, 7);
    private static readonly EcoleCarteLue Ecole = new("Complexe Scolaire La Réussite", "Niamey", "+227 20 00 00 00", null);
    private readonly GenieSoftApiFactory _fabrique;

    public VerificationCarteControllerTests(GenieSoftApiFactory fabrique) => _fabrique = fabrique;

    /// <summary>Une école au code de carte « T3ST » et une carte valable « K7M2QX9P » de son élève inscrit en 4e B.</summary>
    private async Task CreerCarteAsync()
    {
        using var portee = _fabrique.Services.CreateScope();
        var contexte = portee.ServiceProvider.GetRequiredService<GenieSoftDbContext>();
        if (contexte.Etablissements.Any(e => e.CodeEcoleCarte == "T3ST")) return;

        var maintenant = DateTime.UtcNow.Date;
        var ecole = new Etablissement(PaysConfiguration.IdNiger, "Complexe Scolaire La Réussite", Secteur.Prive);
        ecole.AttribuerCodeEcoleCarte("T3ST", maintenant);
        var statut = new StatutEleve("INSCRIT-VERIF", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(ecole.Id, null, "Aïchatou Mariama", "Abdou Hamani", new DateTime(2012, 1, 1, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var niveau = new NiveauClasse(ecole.Id, "4e", Cycle.College);
        var annee = new AnneeScolaire(ecole.Id, "2026-2027", maintenant.AddMonths(-3), maintenant.AddMonths(6));
        var classe = new Classe(ecole.Id, "4e B", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        var inscription = new Inscription(ecole.Id, eleve.Id, annee.Id, classe.Id, TypeInscription.Nouvelle);
        contexte.AddRange(ecole, statut, eleve, niveau, annee, classe, inscription);
        contexte.Add(CarteScolaire.Emettre(ecole.Id, eleve.Id, inscription.Id, annee.Id, null, 2026, 1, null, maintenant, "K7M2QX9P"));
        await contexte.SaveChangesAsync();
    }

    [Fact]
    public async Task Le_lien_du_QR_montre_la_carte_valide_sans_compte_ni_cache()
    {
        await CreerCarteAsync();

        var reponse = await _fabrique.CreateClient().GetAsync("/C/t3st/k7m2-qx9p");
        var page = await reponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal("text/html", reponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal("no-store", reponse.Headers.CacheControl?.ToString());
        Assert.Equal("noindex, nofollow", reponse.Headers.GetValues("X-Robots-Tag").Single());
        Assert.StartsWith("default-src 'none'", reponse.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Contains("Carte valide", page);
        Assert.Contains("ABDOU HAMANI", page);
        Assert.Contains("4<sup>e</sup> B", page);
        Assert.Contains("K7M2-QX9P", page);
        Assert.DoesNotContain("<script", page);
    }

    [Theory]
    [InlineData("/c/T3ST/P4WX7HKD", "Aucune carte de cet établissement ne porte ce code.")]
    [InlineData("/c/ZZZZ/K7M2QX9P", "Aucune carte ne porte ce code.")]
    [InlineData("/c/T3ST/pas-un-code", "Aucune carte ne porte ce code.")]
    public async Task Un_code_inconnu_repond_404_avec_une_page_lisible(string lien, string attendu)
    {
        await CreerCarteAsync();

        var reponse = await _fabrique.CreateClient().GetAsync(lien);

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.Contains(attendu, await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public void Un_nom_piege_est_affiche_comme_du_texte()
    {
        var page = PageVerificationCarte.Html(new CartePubliqueDto(EtatCartePublique.Valide, "K7M2QX9P", Verifiee,
            Ecole with { Nom = "<img src=x onerror=alert(1)>" }, "<script>alert(1)</script>", "A\"b", "Tle D", "2026-2027", [0xFF, 0xD8, 0xFF]));

        Assert.DoesNotContain("<SCRIPT", page);
        Assert.DoesNotContain("<img src=x", page);
        Assert.Contains("&lt;SCRIPT&gt;", page);
        Assert.Contains("Classe&nbsp;: Tle D", page);
        Assert.Contains("2026&#160;–&#160;2027", page);
        Assert.Contains("src=\"data:image/jpeg;base64,/9j/\"", page);
        Assert.Contains("Vérifiée le 16/12/2026 à 10:42:07", page);
    }

    [Theory]
    [InlineData("data:image/png;base64,iVBORw0KGgo=", true)]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=", false)]
    [InlineData("data:image/png;base64,AA\"><script>", false)]
    [InlineData("https://exemple.ne/logo.png", false)]
    public void Seul_un_logo_image_embarque_est_affiche_sinon_les_initiales(string logo, bool affiche)
    {
        var page = PageVerificationCarte.Html(new CartePubliqueDto(EtatCartePublique.Introuvable, "K7M2QX9P", Verifiee, Ecole with { Logo = logo }));

        Assert.Equal(affiche, page.Contains($"src=\"{logo}\""));
        Assert.Equal(!affiche, page.Contains(">CS</span>"));
    }

    [Theory]
    [InlineData(EtatCartePublique.Annulee, "Carte annulée")]
    [InlineData(EtatCartePublique.Expiree, "Carte expirée")]
    public void Une_carte_plus_valable_ne_montre_que_l_ecole_a_appeler(EtatCartePublique etat, string titre)
    {
        var page = PageVerificationCarte.Html(new CartePubliqueDto(etat, "K7M2QX9P", Verifiee, Ecole, Annee: "2025-2026"));

        Assert.Contains(titre, page);
        Assert.Contains("Pour protéger l'élève, cette page n'affiche ni photo ni nom quand la carte n'est plus valable.", page);
        Assert.Contains("<strong>Établissement&nbsp;:</strong> +227 20 00 00 00", page);
        Assert.DoesNotContain("<img", page);
    }
}
