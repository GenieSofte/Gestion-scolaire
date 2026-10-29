using GenieSoft.Application.Matricules.Commands.AttribuerPlageMatricule;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Domain.Regles;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Matricules;

/// <summary>Plages de matricules attribuées par le serveur (RAPPORT.md §139) : à la suite les unes des autres, jamais avant le premier numéro
/// choisi, seulement en mode automatique ; la première verrouille le retour à la saisie manuelle.</summary>
public class AttribuerPlageMatriculeHandlerTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 27, 10, 0, 0, DateTimeKind.Utc);

    private static (AttribuerPlageMatriculeHandler Handler, Etablissement Etablissement, Mock<IPlageMatriculeRepository> Plages, Mock<IUnitOfWork> Uow)
        Creer(bool automatique = true, long? dernier = null, int depart = 1, bool remise = false)
    {
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        etablissement.DefinirNumerotationMatricule(automatique,
            new FormatMatricule("CSB-", AnneeDansMatricule.QuatreChiffres, 4, depart, remise), Maintenant);
        var etablissements = new Mock<IEtablissementRepository>();
        etablissements.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        var plages = new Mock<IPlageMatriculeRepository>();
        plages.Setup(p => p.DernierNumeroAsync(etablissement.Id, It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(dernier);
        var horloge = new Mock<IDateTimeProvider>();
        horloge.SetupGet(h => h.Maintenant).Returns(Maintenant);
        var uow = new Mock<IUnitOfWork>();
        return (new AttribuerPlageMatriculeHandler(etablissements.Object, plages.Object, horloge.Object, uow.Object), etablissement, plages, uow);
    }

    [Fact]
    public async Task La_premiere_plage_commence_au_premier_numero_et_verrouille_le_mode_automatique()
    {
        var (handler, etablissement, plages, uow) = Creer(depart: 1250);

        var plage = await handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, Guid.NewGuid(), ReglesMatricule.CleGlobale, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal((1250L, 1250L + ReglesMatricule.TaillePlage - 1), (plage.Debut, plage.Fin));
        Assert.True(etablissement.MatriculeAutomatiqueVerrouille);
        plages.Verify(p => p.Ajouter(It.Is<PlageMatricule>(x => x.Debut == 1250)), Times.Once);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Les_plages_suivantes_se_suivent_sans_chevauchement()
    {
        var (handler, etablissement, _, _) = Creer(dernier: 100);

        var plage = await handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, Guid.NewGuid(), ReglesMatricule.CleGlobale, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(101, plage.Debut);
    }

    [Fact]
    public async Task En_saisie_manuelle_aucune_plage_n_est_attribuee()
    {
        var (handler, etablissement, plages, _) = Creer(automatique: false);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, Guid.NewGuid(), ReglesMatricule.CleGlobale, Guid.NewGuid()), CancellationToken.None));
        plages.Verify(p => p.Ajouter(It.IsAny<PlageMatricule>()), Times.Never);
    }

    [Theory]
    [InlineData(false, "2026")]   // compteur global : une année est refusée
    [InlineData(true, "global")]  // compteur annuel : « global » est refusé
    [InlineData(true, "2031")]    // année invraisemblable
    public async Task Un_compteur_qui_ne_correspond_pas_au_modele_est_refuse(bool remise, string cle)
    {
        var (handler, etablissement, _, _) = Creer(remise: remise);

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, Guid.NewGuid(), cle, Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task La_meme_demande_renvoyee_recoit_la_meme_plage_sans_en_reserver_une_autre()
    {
        // RAPPORT.md §141 : la réponse s'est perdue, le poste renvoie la même demande.
        var (handler, etablissement, plages, uow) = Creer();
        var appareil = Guid.NewGuid();
        var demande = Guid.NewGuid();
        plages.Setup(p => p.ObtenirParDemandeAsync(etablissement.Id, demande, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlageMatricule(etablissement.Id, appareil, ReglesMatricule.CleGlobale, 51, 100, Maintenant, demande));

        var plage = await handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, appareil, ReglesMatricule.CleGlobale, demande), CancellationToken.None);

        Assert.Equal((51L, 100L), (plage.Debut, plage.Fin));
        plages.Verify(p => p.Ajouter(It.IsAny<PlageMatricule>()), Times.Never);
        uow.Verify(u => u.EnregistrerAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Une_demande_reprise_par_un_autre_poste_est_refusee()
    {
        var (handler, etablissement, plages, _) = Creer();
        var demande = Guid.NewGuid();
        plages.Setup(p => p.ObtenirParDemandeAsync(etablissement.Id, demande, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlageMatricule(etablissement.Id, Guid.NewGuid(), ReglesMatricule.CleGlobale, 1, 50, Maintenant, demande));

        await Assert.ThrowsAsync<DomainException>(() =>
            handler.Handle(new AttribuerPlageMatriculeCommand(etablissement.Id, Guid.NewGuid(), ReglesMatricule.CleGlobale, demande), CancellationToken.None));
    }
}
