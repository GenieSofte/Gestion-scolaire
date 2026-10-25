using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AcceptationConditionsTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Une_acceptation_retient_qui_a_accepte_quelle_version_et_quand()
    {
        var etablissementId = Guid.NewGuid();
        var utilisateurId = Guid.NewGuid();

        var acceptation = new AcceptationConditions(etablissementId, utilisateurId, DocumentsLegaux.ConditionsUtilisation, "2026-10-25", Maintenant);

        Assert.NotEqual(Guid.Empty, acceptation.Id);
        Assert.Equal(etablissementId, acceptation.EtablissementId);
        Assert.Equal(utilisateurId, acceptation.UtilisateurId);
        Assert.Equal("conditions_utilisation", acceptation.Document);
        Assert.Equal("2026-10-25", acceptation.Version);
        Assert.Equal(Maintenant, acceptation.AccepteeLe);
    }

    [Fact]
    public void L_utilisateur_est_obligatoire()
    {
        Assert.Throws<DomainException>(() =>
            new AcceptationConditions(Guid.NewGuid(), Guid.Empty, DocumentsLegaux.ConditionsUtilisation, "2026-10-25", Maintenant));
    }

    [Theory]
    [InlineData("politique_inconnue")]
    [InlineData("")]
    public void Seuls_les_documents_connus_s_acceptent(string document)
    {
        Assert.Throws<DomainException>(() =>
            new AcceptationConditions(Guid.NewGuid(), Guid.NewGuid(), document, "2026-10-25", Maintenant));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("une-version-bien-trop-longue-pour-la-colonne")]
    public void La_version_est_obligatoire_et_courte(string version)
    {
        Assert.Throws<DomainException>(() =>
            new AcceptationConditions(Guid.NewGuid(), Guid.NewGuid(), DocumentsLegaux.ConditionsUtilisation, version, Maintenant));
    }
}
