using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalSynchronisationTests
{
    [Fact]
    public void Constructeur_cree_un_journal_en_cours()
    {
        var appareilId = Guid.NewGuid();
        var debut = DateTime.UtcNow;
        var journal = new JournalSynchronisation(Guid.NewGuid(), appareilId, debut);

        Assert.NotEqual(Guid.Empty, journal.Id);
        Assert.Equal(appareilId, journal.AppareilId);
        Assert.Equal(debut, journal.DebutSync);
        Assert.Equal(StatutSynchronisation.EnCours, journal.Statut);
        Assert.Null(journal.FinSync);
    }

    [Fact]
    public void Constructeur_refuse_appareil_vide()
    {
        Assert.Throws<DomainException>(() => new JournalSynchronisation(Guid.NewGuid(), Guid.Empty, DateTime.UtcNow));
    }

    [Fact]
    public void Terminer_met_a_jour_les_compteurs_et_le_statut()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var fin = DateTime.UtcNow;

        journal.Terminer(10, 5, fin, fin);

        Assert.Equal(StatutSynchronisation.Terminee, journal.Statut);
        Assert.Equal(10, journal.EnregistrementsPousses);
        Assert.Equal(5, journal.EnregistrementsTires);
        Assert.Equal(fin, journal.FinSync);
    }

    [Fact]
    public void Terminer_refuse_des_compteurs_negatifs()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Terminer(-1, 0, DateTime.UtcNow, DateTime.UtcNow));
    }

    [Fact]
    public void Terminer_refuse_un_journal_deja_termine()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Terminer(2, 2, DateTime.UtcNow, DateTime.UtcNow));
    }

    [Fact]
    public void Echouer_met_a_jour_le_statut()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        var fin = DateTime.UtcNow;

        journal.Echouer(fin, fin);

        Assert.Equal(StatutSynchronisation.Echouee, journal.Statut);
        Assert.Equal(fin, journal.FinSync);
    }

    [Fact]
    public void Echouer_refuse_un_journal_deja_termine()
    {
        var journal = new JournalSynchronisation(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        journal.Terminer(1, 1, DateTime.UtcNow, DateTime.UtcNow);

        Assert.Throws<DomainException>(() => journal.Echouer(DateTime.UtcNow, DateTime.UtcNow));
    }
}
