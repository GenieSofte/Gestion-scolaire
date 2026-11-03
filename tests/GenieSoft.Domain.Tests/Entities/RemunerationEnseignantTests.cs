using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class RemunerationEnseignantTests
{
    [Fact]
    public void L_identifiant_est_celui_de_l_enseignant()
    {
        var enseignantId = Guid.NewGuid();

        var remuneration = new RemunerationEnseignant(Guid.NewGuid(), enseignantId, ModeRemuneration.Mensuel, 150_000m);

        Assert.Equal(enseignantId, remuneration.Id);
        Assert.Equal(enseignantId, remuneration.EnseignantId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Un_montant_nul_ou_negatif_est_refuse(decimal montant) =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Horaire, montant));

    [Fact]
    public void Un_montant_trop_precis_est_refuse() =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 10.123m));

    [Fact]
    public void Un_mode_inconnu_est_refuse() =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), (ModeRemuneration)9, 1000m));

    [Fact]
    public void Un_enseignant_vide_est_refuse() =>
        Assert.Throws<DomainException>(() => new RemunerationEnseignant(Guid.NewGuid(), Guid.Empty, ModeRemuneration.Mensuel, 1000m));

    [Fact]
    public void Modifier_change_le_mode_et_le_montant()
    {
        var remuneration = new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 150_000m);
        var maintenant = DateTime.UtcNow;

        remuneration.Modifier(ModeRemuneration.Horaire, 2_000m, maintenant);

        Assert.Equal(ModeRemuneration.Horaire, remuneration.Mode);
        Assert.Equal(2_000m, remuneration.Montant);
        Assert.Equal(maintenant, remuneration.DateModification);
    }

    [Fact]
    public void Modifier_refuse_un_montant_nul()
    {
        var remuneration = new RemunerationEnseignant(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 150_000m);

        Assert.Throws<DomainException>(() => remuneration.Modifier(ModeRemuneration.Mensuel, 0m, DateTime.UtcNow));
        Assert.Equal(150_000m, remuneration.Montant);
    }

    [Fact]
    public void Verifier_refuse_une_ligne_dont_l_identifiant_n_est_pas_celui_de_l_enseignant() =>
        Assert.Throws<DomainException>(() => RemunerationEnseignant.Verifier(Guid.NewGuid(), Guid.NewGuid(), ModeRemuneration.Mensuel, 1000m));
}
