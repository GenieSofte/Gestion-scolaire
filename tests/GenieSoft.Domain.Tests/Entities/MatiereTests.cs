using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class MatiereTests
{
    [Fact]
    public void Constructeur_cree_une_matiere_valide()
    {
        var etablissementId = Guid.NewGuid();

        var matiere = new Matiere(etablissementId, "Mathématiques", "MATH");

        Assert.NotEqual(Guid.Empty, matiere.Id);
        Assert.Equal(etablissementId, matiere.EtablissementId);
        Assert.Equal("Mathématiques", matiere.Nom);
        Assert.Equal("MATH", matiere.Code);
    }

    [Fact]
    public void Constructeur_accepte_un_code_absent()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Éducation civique");

        Assert.Null(matiere.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new Matiere(Guid.NewGuid(), ""));
    }

    [Fact]
    public void Modifier_met_a_jour_le_nom_et_le_code()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Mathématiques", "MATH");
        var maintenant = DateTime.UtcNow;

        matiere.Modifier("Mathématiques appliquées", "MATHA", maintenant);

        Assert.Equal("Mathématiques appliquées", matiere.Nom);
        Assert.Equal("MATHA", matiere.Code);
        Assert.Equal(maintenant, matiere.DateModification);
    }

    [Fact]
    public void Modifier_accepte_un_code_absent()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Mathématiques", "MATH");

        matiere.Modifier("Mathématiques", null, DateTime.UtcNow);

        Assert.Null(matiere.Code);
    }

    [Fact]
    public void Modifier_refuse_un_nom_vide()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Mathématiques", "MATH");

        Assert.Throws<DomainException>(() => matiere.Modifier("", "MATH", DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_la_matiere()
    {
        var matiere = new Matiere(Guid.NewGuid(), "Mathématiques", "MATH");
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        matiere.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(matiere.EstSupprime);
        Assert.Equal(maintenant, matiere.SupprimeLe);
        Assert.Equal(utilisateurId, matiere.SupprimeParId);
    }
}
