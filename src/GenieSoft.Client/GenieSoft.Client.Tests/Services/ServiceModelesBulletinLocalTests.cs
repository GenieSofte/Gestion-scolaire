using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Gestion des modèles de bulletin sur une VRAIE base SQLite locale (RAPPORT.md §119) : copie d'un modèle fourni, modification
/// (sur place, ou nouvelle version quand des bulletins l'ont utilisé), modèle par défaut, retrait et affectation à un niveau. Les modèles
/// fournis par GénieSchool sont ceux que la migration sème. Chaque test crée son propre établissement : la base locale de test est
/// PARTAGÉE, rien n'est supposé de son contenu.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceModelesBulletinLocalTests : IDisposable
{
    public ServiceModelesBulletinLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly ServiceModelesBulletinLocal Service = new();
    private static readonly string[] Gestion = [CodesPermission.GabaritBulletinCreer];

    private sealed record Monde(Guid EtablissementId, Guid FourniId, string NomFourni, Guid NiveauId);

    private static async Task<Monde> CreerMondeAsync(string[]? permissions = null)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher("Secret-1234567"), "Mariama Issa");
        contexte.Utilisateurs.Add(utilisateur);
        var niveau = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveau);
        await contexte.SaveChangesAsync(Ct);

        var fourni = await contexte.GabaritsBulletin.AsNoTracking()
            .SingleAsync(g => g.Systeme && g.Nom == ModelesBulletinPrets.NomCollegeLycee && !g.Archive, Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions ?? Gestion);
        return new Monde(etablissement.Id, fourni.Id, fourni.Nom, niveau.Id);
    }

    private static async Task<GabaritBulletin> LireAsync(Guid id)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.GabaritsBulletin.AsNoTracking().SingleAsync(g => g.Id == id, Ct);
    }

    private static async Task<List<GabaritBulletin>> LireModelesAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.GabaritsBulletin.AsNoTracking().Where(g => g.EtablissementId == etablissementId).OrderBy(g => g.Version).ToListAsync(Ct);
    }

    private static async Task<List<JournalAudit>> LireAuditAsync(Guid etablissementId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return await contexte.JournauxAudit.AsNoTracking().Where(a => a.EtablissementId == etablissementId).OrderBy(a => a.Horodatage).ToListAsync(Ct);
    }

    private static async Task<Guid?> LireFamilleDuNiveauAsync(Guid niveauId)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        return (await contexte.NiveauxClasses.AsNoTracking().SingleAsync(n => n.Id == niveauId, Ct)).ModeleBulletinId;
    }

    private static DefinitionModeleBulletin AvecTitre(string titre) => ModelesBulletinPrets.CollegeLycee with
    {
        Presentation = ModelesBulletinPrets.CollegeLycee.Presentation with { Titre = titre },
    };

    [Fact]
    public async Task Dupliquer_un_modele_fourni_cree_une_copie_de_l_ecole_en_version_1_et_la_journalise()
    {
        var monde = await CreerMondeAsync();

        var id = await Service.DupliquerAsync(monde.FourniId, "  Bulletin 6e  ", Ct);

        var copie = await LireAsync(id);
        Assert.Equal("Bulletin 6e", copie.Nom);
        Assert.False(copie.Systeme);
        Assert.False(copie.ParDefaut);
        Assert.Equal(monde.EtablissementId, copie.EtablissementId);
        Assert.Equal(1, copie.Version);
        Assert.Equal(id, copie.Famille);
        Assert.Equal(ModelesBulletinPrets.CollegeLycee.Presentation.Titre, copie.DefinitionTypee!.Presentation.Titre);
        var audit = Assert.Single(await LireAuditAsync(monde.EtablissementId));
        Assert.Equal(nameof(GabaritBulletin), audit.TypeEntite);
        Assert.Equal(id, audit.EntiteId);
    }

    [Fact]
    public async Task Dupliquer_refuse_un_nom_deja_pris_meme_sans_tenir_compte_de_la_casse()
    {
        var monde = await CreerMondeAsync();
        await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);

        var surCopie = await Assert.ThrowsAsync<DomainException>(() => Service.DupliquerAsync(monde.FourniId, "BULLETIN 6E", Ct));
        var surFourni = await Assert.ThrowsAsync<DomainException>(() => Service.DupliquerAsync(monde.FourniId, monde.NomFourni.ToUpperInvariant(), Ct));

        Assert.Equal("Un autre modèle de l'école porte déjà ce nom.", surCopie.Message);
        Assert.Equal("Un autre modèle de l'école porte déjà ce nom.", surFourni.Message);
        Assert.Single(await LireModelesAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Sans_le_droit_de_gestion_rien_ne_se_fait()
    {
        var monde = await CreerMondeAsync([CodesPermission.GabaritBulletinConsulter]);

        var erreur = await Assert.ThrowsAnyAsync<Exception>(() => Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct));

        Assert.Equal(GardeDroits.MessageRefus("dupliquer un modèle de bulletin"), erreur.Message);
        Assert.Empty(await LireModelesAsync(monde.EtablissementId));
    }

    [Fact]
    public async Task Un_modele_fourni_ne_se_modifie_jamais()
    {
        var monde = await CreerMondeAsync();

        var erreur = await Assert.ThrowsAsync<DomainException>(
            () => Service.ModifierAsync(monde.FourniId, "Autre nom", ModelesBulletinPrets.CollegeLycee, Ct));

        Assert.StartsWith("Un modèle fourni par GénieSchool ne se modifie pas", erreur.Message);
    }

    [Fact]
    public async Task Modifier_un_modele_sans_bulletin_le_change_sur_place()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        var definition = AvecTitre("Relevé de notes");
        definition = definition with { Presentation = definition.Presentation with { LignesEntete = ["École Saint-Jean"] } };

        var enService = await Service.ModifierAsync(id, "Bulletin 6e (2026)", definition, Ct);

        Assert.Equal(id, enService);
        var modele = Assert.Single(await LireModelesAsync(monde.EtablissementId));
        Assert.Equal("Bulletin 6e (2026)", modele.Nom);
        Assert.Equal(1, modele.Version);
        Assert.False(modele.Archive);
        Assert.Equal("Relevé de notes", modele.DefinitionTypee!.Presentation.Titre);
        Assert.Equal(["École Saint-Jean"], modele.DefinitionTypee.Presentation.LignesEntete);
    }

    [Fact]
    public async Task Modifier_un_modele_deja_utilise_cree_une_version_2_et_garde_la_1_pour_les_anciens_bulletins()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        await Service.DefinirParDefautAsync(id, Ct);
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            contexte.Bulletins.Add(new Bulletin(monde.EtablissementId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null, id));
            await contexte.SaveChangesAsync(Ct);
        }

        var enService = await Service.ModifierAsync(id, "Bulletin 6e", AvecTitre("Nouveau titre"), Ct);

        Assert.NotEqual(id, enService);
        var modeles = await LireModelesAsync(monde.EtablissementId);
        Assert.Equal(2, modeles.Count);
        var v1 = modeles.Single(m => m.Version == 1);
        var v2 = modeles.Single(m => m.Version == 2);
        Assert.Equal(id, v1.Id);
        Assert.True(v1.Archive);
        Assert.False(v1.ParDefaut);
        Assert.Equal(ModelesBulletinPrets.CollegeLycee.Presentation.Titre, v1.DefinitionTypee!.Presentation.Titre);
        Assert.Equal(enService, v2.Id);
        Assert.Equal(v1.Famille, v2.Famille);
        Assert.False(v2.Archive);
        Assert.True(v2.ParDefaut);
        Assert.Equal("Nouveau titre", v2.DefinitionTypee!.Presentation.Titre);
    }

    [Fact]
    public async Task Une_definition_invalide_est_refusee_avec_son_message()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Service.ModifierAsync(id, "Bulletin 6e", AvecTitre("   "), Ct));

        Assert.StartsWith("Le titre du bulletin est obligatoire", erreur.Message);
        Assert.Equal(ModelesBulletinPrets.CollegeLycee.Presentation.Titre, (await LireAsync(id)).DefinitionTypee!.Presentation.Titre);
    }

    [Fact]
    public async Task Il_n_y_a_jamais_deux_modeles_par_defaut_pour_une_ecole()
    {
        var monde = await CreerMondeAsync();
        var premier = await Service.DupliquerAsync(monde.FourniId, "Premier", Ct);
        var second = await Service.DupliquerAsync(monde.FourniId, "Second", Ct);

        await Service.DefinirParDefautAsync(premier, Ct);
        await Service.DefinirParDefautAsync(second, Ct);

        Assert.False((await LireAsync(premier)).ParDefaut);
        Assert.True((await LireAsync(second)).ParDefaut);
        Assert.Single((await LireModelesAsync(monde.EtablissementId)).Where(m => m.ParDefaut));
    }

    [Fact]
    public async Task Un_modele_fourni_ne_devient_pas_le_modele_par_defaut_de_l_ecole()
    {
        var monde = await CreerMondeAsync();

        await Assert.ThrowsAsync<DomainException>(() => Service.DefinirParDefautAsync(monde.FourniId, Ct));
    }

    [Fact]
    public async Task Retirer_un_modele_utilise_par_un_niveau_est_refuse_avec_le_nom_du_niveau()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        await Service.AffecterAuNiveauAsync(monde.NiveauId, (await LireAsync(id)).Famille, Ct);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverAsync(id, Ct));

        Assert.Contains("est utilisé par le niveau 6ème", erreur.Message);
        Assert.False((await LireAsync(id)).Archive);
    }

    [Fact]
    public async Task Retirer_un_modele_libre_l_archive_et_libere_son_nom()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        await Service.DefinirParDefautAsync(id, Ct);

        await Service.ArchiverAsync(id, Ct);

        var modele = await LireAsync(id);
        Assert.True(modele.Archive);
        Assert.False(modele.ParDefaut);
        // Le nom redevient disponible : un modèle retiré ne bloque plus la copie sous le même nom.
        await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
    }

    [Fact]
    public async Task Un_modele_fourni_ne_se_retire_pas()
    {
        var monde = await CreerMondeAsync();

        await Assert.ThrowsAsync<DomainException>(() => Service.ArchiverAsync(monde.FourniId, Ct));
    }

    [Fact]
    public async Task Affecter_un_modele_a_un_niveau_puis_revenir_au_modele_par_defaut()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        var famille = (await LireAsync(id)).Famille;

        await Service.AffecterAuNiveauAsync(monde.NiveauId, famille, Ct);
        Assert.Equal(famille, await LireFamilleDuNiveauAsync(monde.NiveauId));

        await Service.AffecterAuNiveauAsync(monde.NiveauId, null, Ct);
        Assert.Null(await LireFamilleDuNiveauAsync(monde.NiveauId));
    }

    [Fact]
    public async Task Affecter_un_modele_retire_ou_inconnu_est_refuse()
    {
        var monde = await CreerMondeAsync();
        var id = await Service.DupliquerAsync(monde.FourniId, "Bulletin 6e", Ct);
        var famille = (await LireAsync(id)).Famille;
        await Service.ArchiverAsync(id, Ct);

        var retire = await Assert.ThrowsAsync<DomainException>(() => Service.AffecterAuNiveauAsync(monde.NiveauId, famille, Ct));
        var inconnu = await Assert.ThrowsAsync<DomainException>(() => Service.AffecterAuNiveauAsync(monde.NiveauId, Guid.NewGuid(), Ct));

        Assert.Equal("Ce modèle n'est plus proposé : choisissez-en un autre.", retire.Message);
        Assert.Equal("Ce modèle n'est plus proposé : choisissez-en un autre.", inconnu.Message);
        Assert.Null(await LireFamilleDuNiveauAsync(monde.NiveauId));
    }

    [Fact]
    public async Task Le_niveau_d_une_autre_ecole_est_introuvable()
    {
        var monde = await CreerMondeAsync();
        Guid niveauAutreId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var autre = new Etablissement(Guid.NewGuid(), "Autre école", Secteur.Prive);
            contexte.Etablissements.Add(autre);
            var niveau = new NiveauClasse(autre.Id, "6ème", Cycle.College);
            contexte.NiveauxClasses.Add(niveau);
            await contexte.SaveChangesAsync(Ct);
            niveauAutreId = niveau.Id;
        }

        var erreur = await Assert.ThrowsAsync<DomainException>(() => Service.AffecterAuNiveauAsync(niveauAutreId, null, Ct));

        Assert.Equal("Niveau introuvable.", erreur.Message);
        Assert.Null(await LireFamilleDuNiveauAsync(monde.NiveauId));
    }
}
