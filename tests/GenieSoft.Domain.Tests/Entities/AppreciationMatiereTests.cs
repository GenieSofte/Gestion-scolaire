using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>L'appréciation d'un enseignant sur un élève dans sa matière (RAPPORT.md §121).</summary>
public class AppreciationMatiereTests
{
    private static readonly Guid Etablissement = Guid.NewGuid();
    private static readonly Guid Auteur = Guid.NewGuid();
    private static readonly DateTime Maintenant = new(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);

    private static AppreciationMatiere Nouvelle(string? texte = "Élève sérieux.") =>
        new(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), texte, Auteur);

    [Fact]
    public void Une_appreciation_garde_son_texte_nettoye_et_son_auteur()
    {
        var appreciation = Nouvelle("  Élève   sérieux,\n doit poursuivre.  ");

        Assert.Equal("Élève sérieux, doit poursuivre.", appreciation.Texte);
        Assert.Equal(Auteur, appreciation.AuteurId);
        Assert.Equal(Etablissement, appreciation.EtablissementId);
        Assert.NotEqual(Guid.Empty, appreciation.Id);
    }

    [Fact]
    public void Un_texte_vide_est_permis()
    {
        Assert.Equal(string.Empty, Nouvelle(null).Texte);
        Assert.Equal(string.Empty, Nouvelle("   ").Texte);
    }

    [Fact]
    public void L_eleve_la_matiere_et_la_periode_sont_obligatoires()
    {
        Assert.Equal("L'élève est obligatoire.",
            Assert.Throws<DomainException>(() => new AppreciationMatiere(Etablissement, Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "x", Auteur)).Message);
        Assert.Equal("La matière est obligatoire.",
            Assert.Throws<DomainException>(() => new AppreciationMatiere(Etablissement, Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), "x", Auteur)).Message);
        Assert.Equal("La période est obligatoire.",
            Assert.Throws<DomainException>(() => new AppreciationMatiere(Etablissement, Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, "x", Auteur)).Message);
    }

    [Fact]
    public void Plus_de_200_caracteres_est_refuse()
    {
        var erreur = Assert.Throws<DomainException>(() => Nouvelle(new string('x', 201)));

        Assert.Equal("L'appréciation ne peut pas dépasser 200 caractères.", erreur.Message);
    }

    [Fact]
    public void Modifier_remplace_le_texte_et_marque_la_modification()
    {
        var appreciation = Nouvelle("Avant");
        var autre = Guid.NewGuid();

        appreciation.Modifier("Après", autre, Maintenant);

        Assert.Equal("Après", appreciation.Texte);
        Assert.Equal(autre, appreciation.AuteurId);
        Assert.Equal(Maintenant, appreciation.DateModification);
    }

    [Fact]
    public void Modifier_avec_un_texte_vide_efface_l_appreciation_sans_la_supprimer()
    {
        var appreciation = Nouvelle("Avant");

        appreciation.Modifier("  ", Auteur, Maintenant);

        Assert.Equal(string.Empty, appreciation.Texte);
        Assert.False(appreciation.EstSupprime);
    }

    [Fact]
    public void Modifier_refuse_un_texte_trop_long_et_garde_l_ancien()
    {
        var appreciation = Nouvelle("Avant");

        Assert.Throws<DomainException>(() => appreciation.Modifier(new string('x', 201), Auteur, Maintenant));

        Assert.Equal("Avant", appreciation.Texte);
        Assert.Null(appreciation.DateModification);
    }
}
