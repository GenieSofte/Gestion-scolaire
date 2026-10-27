using GenieSoft.Application.Rattachement.Queries.TrouverEtablissementParCode;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.Rattachement;

public class TrouverEtablissementParCodeHandlerTests
{
    private readonly Mock<ICodeRattachementRepository> _codes = new();
    private readonly Mock<IEtablissementRepository> _etablissements = new();

    private TrouverEtablissementParCodeHandler Handler() => new(_codes.Object, _etablissements.Object);

    private CodeRattachementEtablissement EcoleAvecCode(Etablissement etablissement)
    {
        var code = new CodeRattachementEtablissement(etablissement.Id, DateTime.UtcNow);
        _codes.Setup(r => r.ObtenirParCodeAsync(code.Code, It.IsAny<CancellationToken>())).ReturnsAsync(code);
        _etablissements.Setup(r => r.ObtenirParIdAsync(etablissement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(etablissement);
        return code;
    }

    [Fact]
    public async Task Le_code_saisi_comme_dicte_retrouve_l_ecole()
    {
        var ecole = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Le Sahel", Secteur.Prive);
        var code = EcoleAvecCode(ecole);
        var dicte = $" {code.Code[..4].ToLowerInvariant()}-{code.Code[4..]} ";

        var trouvee = await Handler().Handle(new TrouverEtablissementParCodeQuery(dicte), CancellationToken.None);

        Assert.Equal(new EtablissementRattachementDto(ecole.Id, "Complexe Scolaire Le Sahel", null), trouvee);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABC")]
    public async Task Un_code_mal_forme_ne_consulte_meme_pas_la_base(string? saisie)
    {
        Assert.Null(await Handler().Handle(new TrouverEtablissementParCodeQuery(saisie), CancellationToken.None));
        _codes.Verify(r => r.ObtenirParCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Un_code_inconnu_ne_retrouve_rien()
    {
        Assert.Null(await Handler().Handle(new TrouverEtablissementParCodeQuery("K7PM-4XQ2"), CancellationToken.None));
    }

    [Fact]
    public async Task Une_ecole_supprimee_ne_recoit_plus_de_poste()
    {
        var ecole = new Etablissement(Guid.NewGuid(), "École fermée", Secteur.Public);
        var code = EcoleAvecCode(ecole);
        ecole.MarquerSupprime(null, DateTime.UtcNow);

        Assert.Null(await Handler().Handle(new TrouverEtablissementParCodeQuery(code.Code), CancellationToken.None));
    }
}
