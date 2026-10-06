using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class PresenceTests
{
    [Fact]
    public void Constructeur_cree_une_presence_valide()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var date = new DateTime(2026, 9, 7, 0, 0, 0, DateTimeKind.Utc);

        var presence = new Presence(etablissementId, eleveId, classeId, date, StatutPresence.Present);

        Assert.NotEqual(Guid.Empty, presence.Id);
        Assert.Equal(eleveId, presence.EleveId);
        Assert.Equal(classeId, presence.ClasseId);
        Assert.Equal(StatutPresence.Present, presence.Statut);
        Assert.Null(presence.MotifAbsenceId);
        Assert.Null(presence.JustificationStatut);
    }

    [Fact]
    public void Constructeur_accepte_motif_absence_et_justification_optionnels()
    {
        var motifAbsenceId = Guid.NewGuid();
        var presence = new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow,
            StatutPresence.Absent, motifAbsenceId, StatutJustification.EnAttente, Guid.NewGuid());

        Assert.Equal(motifAbsenceId, presence.MotifAbsenceId);
        Assert.Equal(StatutJustification.EnAttente, presence.JustificationStatut);
    }

    [Fact]
    public void Constructeur_accepte_matiereId_optionnel()
    {
        var matiereId = Guid.NewGuid();
        var presenceAvecCours = new Presence(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present,
            matiereId: matiereId);
        var presenceSansCours = new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present);

        Assert.Equal(matiereId, presenceAvecCours.MatiereId);
        Assert.Null(presenceSansCours.MatiereId);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Presence(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present));
    }

    [Fact]
    public void Constructeur_refuse_classe_vide()
    {
        Assert.Throws<DomainException>(() =>
            new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, DateTime.UtcNow, StatutPresence.Present));
    }

    [Fact]
    public void Justifier_met_a_jour_le_statut_de_justification()
    {
        var presence = new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent);
        var maintenant = DateTime.UtcNow;

        presence.Justifier(StatutJustification.Justifiee, maintenant);

        Assert.Equal(StatutJustification.Justifiee, presence.JustificationStatut);
        Assert.Equal(maintenant, presence.DateModification);
    }

    [Fact]
    public void Modifier_met_a_jour_le_statut_et_le_motif_absence()
    {
        var presence = new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Present);
        var motifAbsenceId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        presence.Modifier(StatutPresence.Absent, motifAbsenceId, maintenant);

        Assert.Equal(StatutPresence.Absent, presence.Statut);
        Assert.Equal(motifAbsenceId, presence.MotifAbsenceId);
        Assert.Equal(maintenant, presence.DateModification);
    }

    [Fact]
    public void Modifier_efface_le_motif_absence_quand_aucun_nest_fourni()
    {
        var presence = new Presence(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, StatutPresence.Absent, Guid.NewGuid());

        presence.Modifier(StatutPresence.Present, null, DateTime.UtcNow);

        Assert.Equal(StatutPresence.Present, presence.Statut);
        Assert.Null(presence.MotifAbsenceId);
    }
}
