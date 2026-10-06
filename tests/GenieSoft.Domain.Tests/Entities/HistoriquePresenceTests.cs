using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class HistoriquePresenceTests
{
    [Fact]
    public void Constructeur_cree_une_ligne_historique_valide()
    {
        var etablissementId = Guid.NewGuid();
        var presenceId = Guid.NewGuid();
        var modifiePar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        var historique = new HistoriquePresence(
            etablissementId, presenceId, TypeActionHistoriquePresence.Modification,
            StatutPresence.Present, StatutPresence.Absent, null, null, null, null, modifiePar, maintenant);

        Assert.NotEqual(Guid.Empty, historique.Id);
        Assert.Equal(presenceId, historique.PresenceId);
        Assert.Equal(TypeActionHistoriquePresence.Modification, historique.TypeAction);
        Assert.Equal(StatutPresence.Present, historique.AncienStatut);
        Assert.Equal(StatutPresence.Absent, historique.NouveauStatut);
        Assert.Equal(modifiePar, historique.ModifiePar);
    }

    [Fact]
    public void Constructeur_refuse_presence_vide()
    {
        Assert.Throws<DomainException>(() =>
            new HistoriquePresence(
                Guid.NewGuid(), Guid.Empty, TypeActionHistoriquePresence.Creation,
                null, StatutPresence.Present, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_accepte_modifiePar_nul()
    {
        var historique = new HistoriquePresence(
            Guid.NewGuid(), Guid.NewGuid(), TypeActionHistoriquePresence.Justification,
            null, null, null, null, StatutJustification.EnAttente, StatutJustification.Justifiee, null, DateTime.UtcNow);

        Assert.Null(historique.ModifiePar);
        Assert.Equal(StatutJustification.EnAttente, historique.AncienneJustification);
        Assert.Equal(StatutJustification.Justifiee, historique.NouvelleJustification);
    }
}
