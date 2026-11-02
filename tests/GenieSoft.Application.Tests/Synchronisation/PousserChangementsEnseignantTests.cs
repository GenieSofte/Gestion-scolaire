using System.Text.Json;
using GenieSoft.Application.Synchronisation.Commands.PousserChangements;
using GenieSoft.Contracts.Synchronisation;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Synchronisation;

/// <summary>Numéro de carte d'identité et années d'expérience poussés par un poste : mêmes droits et mêmes bornes que l'Api.</summary>
public class PousserChangementsEnseignantTests
{
    private static (PousserChangementsHandler Handler, Enseignant Enseignant) Preparer()
    {
        var etablissementId = Guid.NewGuid();
        var enseignant = new Enseignant(etablissementId, "Amadou", "Ibrahim", Guid.NewGuid(), numeroCarteIdentite: "NE-1111111", anneesExperience: 4);
        var registre = new Mock<IRegistreEntitesSynchronisables>();
        registre.Setup(r => r.ObtenirParIdAsync("enseignant", enseignant.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enseignant);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.EntitesSynchroniseesEnCours).Returns(new HashSet<EntiteBase>());
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(DateTime.UtcNow);
        var handler = new PousserChangementsHandler(registre.Object, new Mock<IChangementServeurRepository>().Object,
            new Mock<IJournalConflitRepository>().Object, new Mock<IJournalAuditRepository>().Object, uow.Object, horloge.Object);
        return (handler, enseignant);
    }

    private static ChangementEntrantDto Modification(Enseignant enseignant, Dictionary<string, object?> valeurs) => new(
        Guid.NewGuid(), "enseignant", enseignant.Id, "Modification",
        valeurs.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
        valeurs.ToDictionary(v => v.Key, _ => DateTime.UtcNow.AddMinutes(1)));

    private static Task<IReadOnlyList<ResultatChangementDto>> Pousser(PousserChangementsHandler handler, Enseignant enseignant,
        ChangementEntrantDto changement, params string[] permissions) =>
        handler.Handle(new PousserChangementsCommand(enseignant.EtablissementId, Guid.NewGuid(), [changement], Permissions: permissions, VersionProtocole: 2),
            CancellationToken.None);

    [Fact]
    public async Task Un_compte_qui_ne_peut_que_desactiver_ne_change_que_le_statut_actif()
    {
        var (handler, enseignant) = Preparer();
        var changement = Modification(enseignant, new()
        {
            [nameof(Enseignant.Actif)] = false,
            [nameof(Enseignant.NumeroCarteIdentite)] = "NE-9999999",
            [nameof(Enseignant.Prenom)] = "Usurpé",
        });

        await Pousser(handler, enseignant, changement, "enseignant.desactiver");

        Assert.False(enseignant.Actif);
        Assert.Equal("NE-1111111", enseignant.NumeroCarteIdentite);
        Assert.Equal("Amadou", enseignant.Prenom);
    }

    [Fact]
    public async Task Un_compte_qui_peut_modifier_change_le_numero_de_carte_d_identite()
    {
        var (handler, enseignant) = Preparer();

        await Pousser(handler, enseignant, Modification(enseignant, new() { [nameof(Enseignant.NumeroCarteIdentite)] = "NE-2222222" }), "enseignant.modifier");

        Assert.Equal("NE-2222222", enseignant.NumeroCarteIdentite);
    }

    [Theory]
    [InlineData(nameof(Enseignant.AnneesExperience), 61)]
    [InlineData(nameof(Enseignant.AnneesExperience), -3)]
    [InlineData(nameof(Enseignant.NumeroCarteIdentite), "123456789012345678901234567890123456789012345678901")]
    public async Task Une_valeur_hors_des_bornes_est_rejetee(string champ, object valeur)
    {
        var (handler, enseignant) = Preparer();

        var resultat = Assert.Single(await Pousser(handler, enseignant, Modification(enseignant, new() { [champ] = valeur }), "enseignant.modifier"));

        Assert.Equal("Rejete", resultat.Statut);
    }
}
