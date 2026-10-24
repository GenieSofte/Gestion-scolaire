using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Application.Utilisateurs.Commands.GenererCodesSecours;
using GenieSoft.Application.Utilisateurs.Commands.RecupererCompteParCodeSecours;
using GenieSoft.Application.Utilisateurs.Queries.ObtenirEtatCodesSecours;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Utilisateurs;

/// <summary>Codes de secours d'un administrateur (mot de passe oublié, lot 2) : générer une série, consulter ce qu'il en reste, reprendre
/// son compte avec un code. Faux dépôt en mémoire : on vérifie ce qui est réellement stocké (jamais un code en clair).</summary>
public class CodesSecoursHandlersTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 24, 10, 0, 0, DateTimeKind.Utc);
    private const string MotDePasseActuel = "MotDePasseAdmin-2026";
    private const string NouveauMotDePasse = "Baobab-Fleuve-Niger-27";

    private sealed class DepotCodes : ICodeSecoursRepository
    {
        public List<CodeSecours> Codes { get; } = [];

        public Task<IReadOnlyList<CodeSecours>> ObtenirParUtilisateurAsync(Guid utilisateurId, Guid etablissementId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CodeSecours>>(Codes.Where(c => c.UtilisateurId == utilisateurId && c.EtablissementId == etablissementId).ToList());

        public void Ajouter(CodeSecours code) => Codes.Add(code);

        public void Supprimer(CodeSecours code) => Codes.Remove(code);
    }

    private sealed class Contexte
    {
        public Utilisateur Admin { get; } = new(Guid.NewGuid(), "a.admin", "hash-admin", "Aïssata Administratrice");
        public DepotCodes Depot { get; } = new();
        public Mock<IUtilisateurRepository> Utilisateurs { get; } = new();
        public Mock<IPasswordHasher> Hasher { get; } = new();
        public Mock<IGenerateurCodesSecours> Generateur { get; } = new();
        public Mock<IDateTimeProvider> Horloge { get; } = new();
        public Mock<IJournalAuditRepository> Journal { get; } = new();
        public Mock<IUnitOfWork> Uow { get; } = new();
        private int _serie;

        public Contexte()
        {
            Utilisateurs.Setup(r => r.ObtenirParIdAsync(Admin.Id, Admin.EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(Admin);
            Utilisateurs.Setup(r => r.ObtenirParNomUtilisateurAsync("a.admin", Admin.EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(Admin);
            Hasher.Setup(h => h.Verifier(It.IsAny<string>(), It.IsAny<string>())).Returns(false);
            Hasher.Setup(h => h.Verifier(MotDePasseActuel, "hash-admin")).Returns(true);
            Hasher.Setup(h => h.Hacher(It.IsAny<string>())).Returns((string clair) => $"hash-de-{clair}");
            Generateur.Setup(g => g.Generer(CodesSecours.NombreParSerie)).Returns(() =>
            {
                _serie++;
                return Enumerable.Range(0, CodesSecours.NombreParSerie).Select(i => $"SERIE{_serie}CODE{i:00}".PadRight(12, 'X')[..12]).ToList();
            });
            Horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        }

        public GenererCodesSecoursHandler Generation() =>
            new(Utilisateurs.Object, Depot, Hasher.Object, Generateur.Object, Horloge.Object, Journal.Object, Uow.Object);

        public RecupererCompteParCodeSecoursHandler Recuperation() =>
            new(Utilisateurs.Object, Depot, Hasher.Object, Horloge.Object, Journal.Object, Uow.Object);

        public async Task<IReadOnlyList<string>> GenererAsync() =>
            (await Generation().Handle(new GenererCodesSecoursCommand(Admin.EtablissementId, Admin.Id, MotDePasseActuel), CancellationToken.None)).Codes;

        public Task<RecupererCompteParCodeSecoursResult> RecupererAsync(string code, string nomUtilisateur = "a.admin", string nouveau = NouveauMotDePasse) =>
            Recuperation().Handle(new RecupererCompteParCodeSecoursCommand(Admin.EtablissementId, nomUtilisateur, code, nouveau), CancellationToken.None);
    }

    // ----- Générer une série -----

    [Fact]
    public async Task Generer_rend_dix_codes_lisibles_et_ne_stocke_que_leurs_empreintes()
    {
        var ctx = new Contexte();

        var codes = await ctx.GenererAsync();

        Assert.Equal(CodesSecours.NombreParSerie, codes.Count);
        Assert.All(codes, c => Assert.Matches("^[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}$", c));
        Assert.Equal(CodesSecours.NombreParSerie, ctx.Depot.Codes.Count);
        Assert.All(ctx.Depot.Codes, stocke => Assert.DoesNotContain(codes, c => stocke.Empreinte.Contains(CodesSecours.Normaliser(c))));
        ctx.Journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.Action == ActionsAudit.GenerationCodesSecours && a.UtilisateurId == ctx.Admin.Id)), Times.Once);
        ctx.Uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Une_nouvelle_serie_annule_toute_la_precedente()
    {
        var ctx = new Contexte();
        var anciens = await ctx.GenererAsync();

        await ctx.GenererAsync();

        Assert.Equal(CodesSecours.NombreParSerie, ctx.Depot.Codes.Count);
        await Assert.ThrowsAsync<CodeSecoursInvalideException>(() => ctx.RecupererAsync(anciens[0]));
    }

    [Fact]
    public async Task Generer_exige_le_mot_de_passe_actuel_et_compte_l_echec()
    {
        var ctx = new Contexte();

        await Assert.ThrowsAsync<MotDePasseActuelIncorrectException>(() =>
            ctx.Generation().Handle(new GenererCodesSecoursCommand(ctx.Admin.EtablissementId, ctx.Admin.Id, "faux"), CancellationToken.None));

        Assert.Empty(ctx.Depot.Codes);
        Assert.Equal(1, ctx.Admin.TentativesEchec);
    }

    // ----- Consulter l'état -----

    [Fact]
    public async Task L_etat_dit_combien_de_codes_restent_et_depuis_quand()
    {
        var ctx = new Contexte();
        var handler = new ObtenirEtatCodesSecoursHandler(ctx.Depot);
        var avant = await handler.Handle(new ObtenirEtatCodesSecoursQuery(ctx.Admin.EtablissementId, ctx.Admin.Id), CancellationToken.None);
        Assert.Equal(0, avant.Restants);
        Assert.Null(avant.GenereLe);

        var codes = await ctx.GenererAsync();
        await ctx.RecupererAsync(codes[3]);

        var apres = await handler.Handle(new ObtenirEtatCodesSecoursQuery(ctx.Admin.EtablissementId, ctx.Admin.Id), CancellationToken.None);
        Assert.Equal(CodesSecours.NombreParSerie - 1, apres.Restants);
        Assert.Equal(Maintenant, apres.GenereLe);
    }

    // ----- Reprendre son compte avec un code -----

    [Fact]
    public async Task Un_bon_code_change_le_mot_de_passe_debloque_coupe_les_sessions_et_ne_resert_plus()
    {
        var ctx = new Contexte();
        var codes = await ctx.GenererAsync();
        // Verrou échu, mais compteur d'échecs encore à 5 : la récupération doit le remettre à zéro.
        for (var i = 0; i < 5; i++) ctx.Admin.EnregistrerEchecConnexion(Maintenant.AddMinutes(-20), 5, TimeSpan.FromMinutes(15));
        var tamponAvant = ctx.Admin.TamponSecurite;

        // Saisie « à la main » : minuscules et espaces.
        var resultat = await ctx.RecupererAsync(codes[0].ToLowerInvariant().Replace('-', ' '));

        Assert.Equal(CodesSecours.NombreParSerie - 1, resultat.CodesRestants);
        Assert.Equal($"hash-de-{NouveauMotDePasse}", ctx.Admin.MotDePasseHash);
        Assert.Equal(0, ctx.Admin.TentativesEchec);
        Assert.NotEqual(tamponAvant, ctx.Admin.TamponSecurite);
        ctx.Journal.Verify(j => j.Ajouter(It.Is<GenieSoft.Domain.Entities.JournalAudit>(a => a.Action == ActionsAudit.RecuperationCodeSecours)), Times.Once);
        await Assert.ThrowsAsync<CodeSecoursInvalideException>(() => ctx.RecupererAsync(codes[0]));
    }

    /// <summary>Identifiant inconnu, code faux : la même exception, donc la même réponse — on ne doit pas pouvoir deviner les comptes.</summary>
    [Fact]
    public async Task Inconnu_et_code_faux_repondent_pareil_et_le_code_faux_compte_comme_un_echec()
    {
        var ctx = new Contexte();
        await ctx.GenererAsync();

        var inconnu = await Assert.ThrowsAsync<CodeSecoursInvalideException>(() => ctx.RecupererAsync("AAAA-BBBB-CCCC", nomUtilisateur: "personne"));
        var faux = await Assert.ThrowsAsync<CodeSecoursInvalideException>(() => ctx.RecupererAsync("AAAA-BBBB-CCCC"));

        Assert.Equal(inconnu.Message, faux.Message);
        Assert.Equal(1, ctx.Admin.TentativesEchec);
    }

    [Fact]
    public async Task Un_compte_bloque_refuse_meme_un_bon_code_sans_le_dire()
    {
        var ctx = new Contexte();
        var codes = await ctx.GenererAsync();
        for (var i = 0; i < 5; i++) ctx.Admin.EnregistrerEchecConnexion(Maintenant, 5, TimeSpan.FromMinutes(15));

        await Assert.ThrowsAsync<CodeSecoursInvalideException>(() => ctx.RecupererAsync(codes[0]));

        Assert.Equal("hash-admin", ctx.Admin.MotDePasseHash);
    }

    [Fact]
    public async Task Un_nouveau_mot_de_passe_trop_simple_est_refuse_avant_tout_et_le_code_reste_valable()
    {
        var ctx = new Contexte();
        var codes = await ctx.GenererAsync();

        await Assert.ThrowsAsync<ErreurValidationException>(() => ctx.RecupererAsync(codes[0], nouveau: "court"));

        Assert.Equal(CodesSecours.NombreParSerie, ctx.Depot.Codes.Count(c => !c.EstUtilise));
        Assert.Equal(0, ctx.Admin.TentativesEchec);
    }
}
