using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class BulletinTests
{
    [Fact]
    public void Constructeur_cree_un_bulletin_valide()
    {
        var etablissementId = Guid.NewGuid();
        var inscriptionId = Guid.NewGuid();
        var periodeId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var generePar = Guid.NewGuid();

        var bulletin = new Bulletin(etablissementId, inscriptionId, periodeId, eleveId, classeId, 1, StatutBulletin.Genere, generePar);

        Assert.NotEqual(Guid.Empty, bulletin.Id);
        Assert.Equal(1, bulletin.Version);
        Assert.Equal(StatutBulletin.Genere, bulletin.Statut);
        Assert.Null(bulletin.CheminFichier);
        Assert.Equal(generePar, bulletin.GenerePar);
        // GabaritBulletinId (Point 2 de l'audit) : null par défaut si omis — compatible avec
        // tout appelant antérieur à l'introduction de ce champ.
        Assert.Null(bulletin.GabaritBulletinId);
    }

    /// <summary>Point 2 de l'audit — GenererBulletinsHandler renseigne toujours ce champ avec le
    /// gabarit effectivement résolu pour la génération.</summary>
    [Fact]
    public void Constructeur_accepte_un_gabaritBulletinId_explicite()
    {
        var gabaritBulletinId = Guid.NewGuid();

        var bulletin = new Bulletin(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null, gabaritBulletinId);

        Assert.Equal(gabaritBulletinId, bulletin.GabaritBulletinId);
    }

    [Fact]
    public void Constructeur_refuse_version_inferieure_a_un()
    {
        Assert.Throws<DomainException>(() => new Bulletin(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0, StatutBulletin.Genere, null));
    }

    [Fact]
    public void Constructeur_refuse_inscription_vide()
    {
        Assert.Throws<DomainException>(() => new Bulletin(
            Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null));
    }

    [Fact]
    public void Publier_change_le_statut_a_Publie()
    {
        var bulletin = new Bulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Genere, null);

        bulletin.Publier(DateTime.UtcNow);

        Assert.Equal(StatutBulletin.Publie, bulletin.Statut);
        Assert.NotNull(bulletin.DateModification);
    }

    [Fact]
    public void Publier_depuis_Corrige_change_le_statut_a_Publie()
    {
        var bulletin = new Bulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2, StatutBulletin.Corrige, null);

        bulletin.Publier(DateTime.UtcNow);

        Assert.Equal(StatutBulletin.Publie, bulletin.Statut);
    }

    [Fact]
    public void Publier_refuse_un_bulletin_deja_publie()
    {
        var bulletin = new Bulletin(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, StatutBulletin.Publie, null);

        Assert.Throws<DomainException>(() => bulletin.Publier(DateTime.UtcNow));
    }
}
