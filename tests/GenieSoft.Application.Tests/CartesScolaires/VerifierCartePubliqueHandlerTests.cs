using GenieSoft.Application.CartesScolaires.Queries.VerifierCartePublique;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Interfaces;
using Moq;
using Xunit;

namespace GenieSoft.Application.Tests.CartesScolaires;

/// <summary>Le verdict de la page publique ouverte par le QR d'une carte (RAPPORT.md §232).</summary>
public class VerifierCartePubliqueHandlerTests
{
    private static readonly EcoleCarteLue Ecole = new("Complexe Scolaire La Réussite", "Niamey", "+227 20 00 00 00", null);
    private static readonly byte[] Photo = [0xFF, 0xD8, 0xFF];

    private readonly Mock<ICartesScolairesRepository> _cartes = new();
    private DateTime _maintenant = new(2026, 12, 16, 9, 42, 7, DateTimeKind.Utc);

    private Task<CartePubliqueDto> Verifier(string? ecole = "B7Q4", string? code = "K7M2QX9P")
    {
        var horloge = new Mock<IDateTimeProvider>();
        horloge.Setup(h => h.Maintenant).Returns(() => _maintenant);
        return new VerifierCartePubliqueHandler(_cartes.Object, horloge.Object)
            .Handle(new VerifierCartePubliqueQuery(ecole, code), CancellationToken.None);
    }

    private void Carte(StatutCarteScolaire statut = StatutCarteScolaire.Valable, bool eleveActif = true, string? classe = "4e B",
        DateTime? finAnnee = null) =>
        _cartes.Setup(r => r.LirePourVerificationAsync("B7Q4", "K7M2QX9P", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VerificationCarteLue(Ecole, new CarteScolaireLue(
                statut, "Abdou Hamani", "Aïchatou Mariama", eleveActif, classe, "2026-2027", finAnnee ?? new DateTime(2027, 6, 30), Photo)));

    [Fact]
    public async Task Une_carte_valable_montre_l_eleve_a_l_heure_du_Niger()
    {
        Carte();

        var verdict = await Verifier(" b7q4 ", "k7m2-qx9p");

        Assert.Equal(new CartePubliqueDto(EtatCartePublique.Valide, "K7M2QX9P", new DateTime(2026, 12, 16, 10, 42, 7), Ecole,
            "Abdou Hamani", "Aïchatou Mariama", "4e B", "2026-2027", Photo), verdict);
    }

    [Theory]
    [InlineData(StatutCarteScolaire.Remplacee, true, "4e B")]
    [InlineData(StatutCarteScolaire.Perdue, true, "4e B")]
    [InlineData(StatutCarteScolaire.Valable, false, "4e B")]
    [InlineData(StatutCarteScolaire.Valable, true, null)]
    public async Task Remplacee_perdue_ou_eleve_parti_la_carte_est_annulee_sans_rien_dire_de_l_eleve(
        StatutCarteScolaire statut, bool eleveActif, string? classe)
    {
        Carte(statut, eleveActif, classe);

        var verdict = await Verifier();

        Assert.Equal(new CartePubliqueDto(EtatCartePublique.Annulee, "K7M2QX9P", new DateTime(2026, 12, 16, 10, 42, 7), Ecole), verdict);
    }

    [Theory]
    [InlineData(22, 59, EtatCartePublique.Valide)] // 23 h 59 au Niger, dernier jour de l'année scolaire
    [InlineData(23, 0, EtatCartePublique.Expiree)] // minuit au Niger
    public async Task La_carte_expire_a_minuit_heure_du_Niger_apres_la_fin_de_l_annee(int heureUtc, int minute, EtatCartePublique attendu)
    {
        Carte(finAnnee: new DateTime(2027, 6, 30));
        _maintenant = new DateTime(2027, 6, 30, heureUtc, minute, 0, DateTimeKind.Utc);

        var verdict = await Verifier();

        Assert.Equal(attendu, verdict.Etat);
        Assert.Equal("2026-2027", verdict.Annee);
        Assert.Equal(attendu == EtatCartePublique.Valide, verdict.Nom is not null && verdict.Photo is not null);
    }

    [Fact]
    public async Task Un_code_absent_de_l_ecole_est_introuvable_et_nomme_l_ecole()
    {
        _cartes.Setup(r => r.LirePourVerificationAsync("B7Q4", "K7M2QX9P", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VerificationCarteLue(Ecole, null));

        var verdict = await Verifier();

        Assert.Equal(new CartePubliqueDto(EtatCartePublique.Introuvable, "K7M2QX9P", new DateTime(2026, 12, 16, 10, 42, 7), Ecole), verdict);
    }

    [Fact]
    public async Task Une_ecole_inconnue_est_introuvable_sans_ecole()
    {
        var verdict = await Verifier();

        Assert.Equal(EtatCartePublique.Introuvable, verdict.Etat);
        Assert.Null(verdict.Ecole);
    }

    [Theory]
    [InlineData("B7Q4", "K7O2QX9P")] // O n'existe pas dans un code
    [InlineData("B7Q4", "K7M2QX9")]
    [InlineData("B7Q", "K7M2QX9P")]
    [InlineData(null, null)]
    public async Task Un_lien_mal_forme_ne_consulte_meme_pas_la_base(string? ecole, string? code)
    {
        var verdict = await Verifier(ecole, code);

        Assert.Equal(EtatCartePublique.Introuvable, verdict.Etat);
        _cartes.Verify(r => r.LirePourVerificationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
