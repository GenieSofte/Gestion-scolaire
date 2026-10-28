using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Textes des conditions d'utilisation et de la politique de confidentialité, inclus dans le poste pour être lus hors ligne.</summary>
public class TexteJuridiqueTests
{
    [Fact]
    public void Le_texte_est_decoupe_en_titre_sections_paragraphes_et_listes()
    {
        var blocs = TexteJuridique.Analyser("""
            # Conditions

            Premier paragraphe
            sur deux lignes.

            ## Article 1 — Objet

            - une **puce** importante ;
            - une autre.

            1. d'abord ;
            2. ensuite.
            """);

        Assert.Equal(
            [TypeBlocJuridique.Titre, TypeBlocJuridique.Paragraphe, TypeBlocJuridique.Section, TypeBlocJuridique.Puce,
             TypeBlocJuridique.Puce, TypeBlocJuridique.Numero, TypeBlocJuridique.Numero],
            blocs.Select(b => b.Type));
        Assert.Equal("Premier paragraphe sur deux lignes.", blocs[1].TexteBrut);
        Assert.Equal("Article 1 — Objet", blocs[2].TexteBrut);
        Assert.Equal(["une ", "puce", " importante ;"], blocs[3].Segments.Select(s => s.Texte));
        Assert.True(blocs[3].Segments[1].Gras);
        Assert.False(blocs[3].Segments[0].Gras);
        Assert.Equal("2.", blocs[6].Marqueur);
        Assert.Equal("ensuite.", blocs[6].TexteBrut);
    }

    [Fact]
    public void Un_sous_titre_est_reconnu()
    {
        var blocs = TexteJuridique.Analyser("""
            ## 1. Premiers pas

            ### Se connecter

            Texte.
            """);

        Assert.Equal([TypeBlocJuridique.Section, TypeBlocJuridique.SousSection, TypeBlocJuridique.Paragraphe], blocs.Select(b => b.Type));
        Assert.Equal("Se connecter", blocs[1].TexteBrut);
    }

    [Fact]
    public void Les_deux_textes_sont_inclus_et_lisibles()
    {
        var conditions = TexteJuridique.Analyser(DocumentsLegauxClient.ConditionsUtilisation);
        var politique = TexteJuridique.Analyser(DocumentsLegauxClient.PolitiqueConfidentialite);

        Assert.Equal("Conditions générales d'utilisation de GénieSchool", conditions[0].TexteBrut);
        Assert.Equal(15, conditions.Count(b => b.Type == TypeBlocJuridique.Section));
        Assert.Equal("Politique de confidentialité de GénieSchool", politique[0].TexteBrut);
        Assert.Contains(politique, b => b.TexteBrut.Contains("2022-59"));
    }

    [Fact]
    public void La_version_en_vigueur_tient_dans_la_colonne_du_serveur()
    {
        Assert.InRange(DocumentsLegauxClient.VersionConditionsUtilisation.Length, 1, DocumentsLegaux.LongueurMaxVersion);
    }
}

[Collection("État applicatif statique séquentiel")]
public class ServiceConditionsUtilisationLocalTests : IDisposable
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private readonly ServiceConditionsUtilisationLocal _service = new();

    public ServiceConditionsUtilisationLocalTests()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Fermer();
    }

    public void Dispose() => SessionUtilisateur.Fermer();

    [Fact]
    public async Task Un_utilisateur_qui_n_a_jamais_accepte_doit_accepter_puis_plus_jamais_pour_la_meme_version()
    {
        var utilisateurId = Guid.NewGuid();
        SessionUtilisateur.Ouvrir(null, utilisateurId, "Aïcha Moussa", []);

        Assert.True(await _service.DoitAccepterAsync(Ct));
        await _service.AccepterAsync(Ct);
        Assert.False(await _service.DoitAccepterAsync(Ct));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var acceptation = await contexte.AcceptationsConditions.SingleAsync(a => a.UtilisateurId == utilisateurId, Ct);
        Assert.Equal(DocumentsLegaux.ConditionsUtilisation, acceptation.Document);
        Assert.Equal(DocumentsLegauxClient.VersionConditionsUtilisation, acceptation.Version);
        // Partira au serveur à la prochaine synchronisation, comme toute saisie faite hors ligne.
        Assert.True(await contexte.ChangementsSortants.AnyAsync(c => c.NomTable == "acceptationconditions" && c.EnregistrementId == acceptation.Id, Ct));
    }

    [Fact]
    public async Task Accepter_deux_fois_ne_cree_qu_une_acceptation()
    {
        var utilisateurId = Guid.NewGuid();
        SessionUtilisateur.Ouvrir(null, utilisateurId, "Aïcha Moussa", []);

        await _service.AccepterAsync(Ct);
        await _service.AccepterAsync(Ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Equal(1, await contexte.AcceptationsConditions.CountAsync(a => a.UtilisateurId == utilisateurId, Ct));
    }

    [Fact]
    public async Task L_acceptation_d_un_collegue_ne_compte_pas()
    {
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Collègue", []);
        await _service.AccepterAsync(Ct);

        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Aïcha Moussa", []);

        Assert.True(await _service.DoitAccepterAsync(Ct));
    }

    [Fact]
    public async Task Sans_session_rien_n_est_demande_ni_enregistre()
    {
        Assert.False(await _service.DoitAccepterAsync(Ct));
        await Assert.ThrowsAsync<DomainException>(() => _service.AccepterAsync(Ct));
    }
}
