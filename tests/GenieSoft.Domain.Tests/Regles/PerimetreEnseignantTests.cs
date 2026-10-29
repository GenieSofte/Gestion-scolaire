using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Périmètre d'un compte Enseignant (RAPPORT.md §143) : ses couples (classe, matière), ses classes de titulaire, rien d'autre.</summary>
public class PerimetreEnseignantTests
{
    private static readonly Guid Etablissement = Guid.NewGuid();
    private static readonly Guid Annee = Guid.NewGuid();
    private static readonly Guid Moi = Guid.NewGuid();
    private static readonly Guid Collegue = Guid.NewGuid();
    private static readonly Guid SixiemeA = Guid.NewGuid();
    private static readonly Guid CinquiemeB = Guid.NewGuid();
    private static readonly Guid Maths = Guid.NewGuid();
    private static readonly Guid Francais = Guid.NewGuid();

    private static AffectationEnseignant Affectation(Guid enseignant, Guid classe, Guid matiere, bool titulaire = false) =>
        new(Etablissement, enseignant, classe, matiere, Annee, professeurPrincipal: titulaire);

    [Fact]
    public void Ne_garde_que_ses_propres_affectations()
    {
        var p = PerimetreEnseignant.Calculer(Moi, [Affectation(Moi, SixiemeA, Maths), Affectation(Collegue, CinquiemeB, Francais)]);

        Assert.True(p.PeutVoirClasse(SixiemeA));
        Assert.False(p.PeutVoirClasse(CinquiemeB));
        Assert.Equal(Moi, p.EnseignantId);
    }

    [Fact]
    public void Ne_note_que_ses_matieres_dans_ses_classes()
    {
        var p = PerimetreEnseignant.Calculer(Moi, [Affectation(Moi, SixiemeA, Maths), Affectation(Moi, CinquiemeB, Francais)]);

        Assert.True(p.PeutNoter(SixiemeA, Maths));
        Assert.False(p.PeutNoter(SixiemeA, Francais));
        Assert.False(p.PeutNoter(CinquiemeB, Maths));
    }

    [Fact]
    public void Seul_le_titulaire_voit_les_bulletins_de_la_classe()
    {
        var p = PerimetreEnseignant.Calculer(Moi, [Affectation(Moi, SixiemeA, Maths, titulaire: true), Affectation(Moi, CinquiemeB, Maths)]);

        Assert.True(p.EstTitulaire(SixiemeA));
        Assert.False(p.EstTitulaire(CinquiemeB));
    }

    [Fact]
    public void Une_affectation_archivee_ne_donne_plus_acces()
    {
        var archivee = Affectation(Moi, SixiemeA, Maths);
        archivee.MarquerSupprime(null, DateTime.UtcNow);

        Assert.False(PerimetreEnseignant.Calculer(Moi, [archivee]).PeutVoirClasse(SixiemeA));
    }

    [Fact]
    public void Sans_fiche_le_perimetre_est_vide()
    {
        Assert.Null(PerimetreEnseignant.Vide.EnseignantId);
        Assert.Empty(PerimetreEnseignant.Vide.Classes);
    }

    [Fact]
    public void Retire_les_permissions_en_trop_au_seul_enseignant()
    {
        string[] permissions = ["note.creer", "presence.justifier"];

        Assert.Equal(["note.creer"], PerimetreEnseignant.PermissionsEffectives(permissions, estEnseignant: true));
        Assert.Equal(permissions, PerimetreEnseignant.PermissionsEffectives(permissions, estEnseignant: false));
    }
}
