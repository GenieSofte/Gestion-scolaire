using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class SessionExamenTests
{
    [Fact]
    public void Constructeur_cree_une_session_en_liste_constituee()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal(TypeExamen.Bepc, session.Type);
        Assert.Equal(EtapeSessionExamen.ListeConstituee, session.Etape);
    }

    [Fact]
    public void Constructeur_refuse_annee_scolaire_vide()
    {
        Assert.Throws<DomainException>(() => new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.Empty));
    }

    [Fact]
    public void Exporter_fait_passer_de_liste_constituee_a_transmise()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        var maintenant = DateTime.UtcNow;

        session.Exporter(maintenant);

        Assert.Equal(EtapeSessionExamen.Transmise, session.Etape);
        Assert.Equal(maintenant, session.DateModification);
    }

    [Fact]
    public void Exporter_refuse_si_deja_transmise()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => session.Exporter(DateTime.UtcNow));
    }

    [Fact]
    public void MarquerConvoques_refuse_si_pas_encore_transmise()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());

        Assert.Throws<DomainException>(() => session.MarquerConvoques(DateTime.UtcNow));
    }

    [Fact]
    public void MarquerConvoques_fait_passer_de_transmise_a_convoques()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);

        session.MarquerConvoques(DateTime.UtcNow);

        Assert.Equal(EtapeSessionExamen.Convoques, session.Etape);
    }

    [Fact]
    public void MarquerResultatsRecus_refuse_si_pas_encore_convoques()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => session.MarquerResultatsRecus(DateTime.UtcNow));
    }

    [Fact]
    public void MarquerResultatsRecus_fait_passer_de_convoques_a_resultats_recus()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        session.MarquerConvoques(DateTime.UtcNow);

        session.MarquerResultatsRecus(DateTime.UtcNow);

        Assert.Equal(EtapeSessionExamen.ResultatsRecus, session.Etape);
    }

    [Fact]
    public void AnnulerTransmission_fait_revenir_de_transmise_a_liste_constituee()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        var maintenant = DateTime.UtcNow;

        session.AnnulerTransmission(maintenant);

        Assert.Equal(EtapeSessionExamen.ListeConstituee, session.Etape);
        Assert.Equal(maintenant, session.DateModification);
    }

    [Fact]
    public void AnnulerTransmission_refuse_si_pas_encore_transmise()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());

        Assert.Throws<DomainException>(() => session.AnnulerTransmission(DateTime.UtcNow));
    }

    [Fact]
    public void AnnulerTransmission_refuse_si_deja_convoquee()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        session.MarquerConvoques(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => session.AnnulerTransmission(DateTime.UtcNow));
    }

    [Fact]
    public void AnnulerConvocation_fait_revenir_de_convoques_a_transmise()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);
        session.MarquerConvoques(DateTime.UtcNow);
        var maintenant = DateTime.UtcNow;

        session.AnnulerConvocation(maintenant);

        Assert.Equal(EtapeSessionExamen.Transmise, session.Etape);
        Assert.Equal(maintenant, session.DateModification);
    }

    [Fact]
    public void AnnulerConvocation_refuse_si_pas_encore_convoquee()
    {
        var session = new SessionExamen(Guid.NewGuid(), TypeExamen.Bepc, Guid.NewGuid());
        session.Exporter(DateTime.UtcNow);

        Assert.Throws<DomainException>(() => session.AnnulerConvocation(DateTime.UtcNow));
    }
}
