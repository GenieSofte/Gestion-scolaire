using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AlerteAbsenceTests
{
    [Fact]
    public void Constructeur_cree_une_alerte_valide_avec_statut_active()
    {
        var alerte = new AlerteAbsence(Guid.NewGuid(), Guid.NewGuid(), TypeAlerte.AbsencesRepetees, 3, "3 absences non justifiées");

        Assert.NotEqual(Guid.Empty, alerte.Id);
        Assert.Equal(TypeAlerte.AbsencesRepetees, alerte.TypeAlerte);
        Assert.Equal(3, alerte.SeuilAtteint);
        Assert.Equal(StatutAlerte.Active, alerte.Statut);
    }

    [Fact]
    public void Constructeur_accepte_seuil_et_message_optionnels()
    {
        var alerte = new AlerteAbsence(Guid.NewGuid(), Guid.NewGuid(), TypeAlerte.Decrochage);

        Assert.Null(alerte.SeuilAtteint);
        Assert.Null(alerte.Message);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new AlerteAbsence(Guid.NewGuid(), Guid.Empty, TypeAlerte.RetardsRepetes));
    }

    [Fact]
    public void Constructeur_accepte_un_message_de_exactement_500_caracteres()
    {
        var message = new string('a', 500);
        var alerte = new AlerteAbsence(Guid.NewGuid(), Guid.NewGuid(), TypeAlerte.AbsencesRepetees, message: message);

        Assert.Equal(message, alerte.Message);
    }

    [Fact]
    public void Constructeur_refuse_un_message_de_501_caracteres()
    {
        var message = new string('a', 501);
        Assert.Throws<DomainException>(() => new AlerteAbsence(Guid.NewGuid(), Guid.NewGuid(), TypeAlerte.AbsencesRepetees, message: message));
    }

    [Fact]
    public void ChangerStatut_met_a_jour_le_statut()
    {
        var alerte = new AlerteAbsence(Guid.NewGuid(), Guid.NewGuid(), TypeAlerte.AbsencesRepetees);
        var maintenant = DateTime.UtcNow;

        alerte.ChangerStatut(StatutAlerte.Traitee, maintenant);

        Assert.Equal(StatutAlerte.Traitee, alerte.Statut);
        Assert.Equal(maintenant, alerte.DateModification);
    }
}
