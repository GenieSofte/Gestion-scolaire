using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>RAPPORT.md §221 : deux postes hors ligne peuvent saisir le même matricule ; le second est refusé avec un message clair.
/// Un élève sans matricule n'est jamais en conflit.</summary>
public class PousserChangementsMatriculeTests
{
    private static readonly Guid EtablissementId = Guid.NewGuid();

    private static async Task<(ResultatChangementDto Resultat, Mock<IRegistreEntitesSynchronisables> Registre)> CreerEleve(string? matricule, string? porteur)
    {
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        var eleves = new Mock<IEleveRepository>();
        eleves.Setup(r => r.PorteurMatriculeAsync(EtablissementId, It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(porteur);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            eleves: eleves.Object);

        var valeurs = new Dictionary<string, object?>
        {
            [nameof(Eleve.EtablissementId)] = EtablissementId,
            [nameof(Eleve.NumeroMatricule)] = matricule,
            [nameof(Eleve.Prenom)] = "Awa",
            [nameof(Eleve.Nom)] = "Kader",
            [nameof(Eleve.DateNaissance)] = new DateTime(2012, 4, 9, 0, 0, 0, DateTimeKind.Utc),
            [nameof(Eleve.StatutEleveId)] = Guid.NewGuid(),
            [nameof(Eleve.Actif)] = true,
        };
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "eleve", Guid.NewGuid(), "Creation",
            valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)), valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow));
        var resultat = Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.creer"], VersionProtocole: 2), CancellationToken.None));
        return (resultat, registre);
    }

    [Fact]
    public async Task Un_matricule_deja_attribue_sur_le_serveur_est_refuse_avec_un_message_clair()
    {
        var (resultat, registre) = await CreerEleve("0152", "Moussa Traoré");

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("Le matricule 0152 est déjà attribué à Moussa Traoré : ce changement n'a pas été envoyé. Corrigez le matricule de Awa Kader.", resultat.Motif);
        registre.Verify(r => r.Ajouter(It.IsAny<EntiteBase>()), Times.Never);
    }

    [Fact]
    public async Task Un_eleve_sans_matricule_est_accepte()
    {
        var (resultat, registre) = await CreerEleve(null, "Moussa Traoré");

        Assert.NotEqual("Rejete", resultat.Statut);
        registre.Verify(r => r.Ajouter(It.Is<EntiteBase>(e => e is Eleve && ((Eleve)e).NumeroMatricule == null)), Times.Once);
    }

    private static async Task<ResultatChangementDto> ModifierMatricule(string? avant, string apres, bool automatique)
    {
        var eleve = new Eleve(EtablissementId, avant, "Awa", "Kader", new DateTime(2012, 4, 9, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());
        var ecole = new Etablissement(Guid.NewGuid(), "Lycée", default);
        ecole.DefinirNumerotationMatricule(automatique, new GenieSoft.Domain.Regles.FormatMatricule("CSB-", GenieSoft.Domain.Regles.AnneeDansMatricule.Aucune, 4, 1, false), DateTime.UtcNow);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("eleve", eleve.Id, It.IsAny<CancellationToken>())).ReturnsAsync(eleve);
        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(r => r.ObtenirParIdAsync(EtablissementId, It.IsAny<CancellationToken>())).ReturnsAsync(ecole);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object,
            etablissements: etablissements.Object, eleves: new Mock<IEleveRepository>().Object);
        var changement = new ChangementEntrantDto(Guid.NewGuid(), "eleve", eleve.Id, "Modification",
            new() { [nameof(Eleve.NumeroMatricule)] = JsonSerializer.SerializeToElement(apres) },
            new() { [nameof(Eleve.NumeroMatricule)] = DateTime.UtcNow.AddMinutes(1) });
        return Assert.Single(await handler.Handle(
            new PousserChangementsCommand(EtablissementId, Guid.NewGuid(), [changement], Permissions: ["eleve.modifier"], VersionProtocole: 2), CancellationToken.None));
    }

    [Fact]
    public async Task En_mode_automatique_un_matricule_attribue_ne_se_corrige_pas()
    {
        var resultat = await ModifierMatricule("0152", "0999", automatique: true);

        Assert.Equal("Rejete", resultat.Statut);
        Assert.Equal("La numérotation des matricules est automatique : le matricule 0152 de Awa Kader ne se modifie pas.", resultat.Motif);
    }

    [Fact]
    public async Task En_mode_automatique_un_eleve_sans_matricule_peut_en_recevoir_un()
    {
        Assert.NotEqual("Rejete", (await ModifierMatricule(null, "0153", automatique: true)).Statut);
    }

    [Fact]
    public async Task En_mode_manuel_un_matricule_se_corrige()
    {
        Assert.NotEqual("Rejete", (await ModifierMatricule("0152", "0999", automatique: false)).Statut);
    }
}
