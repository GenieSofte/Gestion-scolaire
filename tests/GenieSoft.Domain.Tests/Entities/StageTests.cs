using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class StageTests
{
    private static Stage CreerStageValide() => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Atelier Diallo & Fils", "Zone industrielle, Niamey", "Maintenance de systèmes automatisés",
        Guid.NewGuid(), "Issoufou Boubacar", "+227 90 00 00 00", "issoufou@atelier-diallo.ne",
        new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

    [Fact]
    public void Constructeur_cree_un_stage_valide()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var enseignantTuteurId = Guid.NewGuid();

        var stage = new Stage(
            etablissementId, eleveId, classeId, anneeScolaireId,
            "Atelier Diallo & Fils", "Zone industrielle, Niamey", "Maintenance de systèmes automatisés",
            enseignantTuteurId, "Issoufou Boubacar", "+227 90 00 00 00", "issoufou@atelier-diallo.ne",
            new DateTime(2026, 3, 1), new DateTime(2026, 3, 29));

        Assert.NotEqual(Guid.Empty, stage.Id);
        Assert.Equal(etablissementId, stage.EtablissementId);
        Assert.Equal(eleveId, stage.EleveId);
        Assert.Equal(classeId, stage.ClasseId);
        Assert.Equal(anneeScolaireId, stage.AnneeScolaireId);
        Assert.Equal("Atelier Diallo & Fils", stage.NomEntreprise);
        Assert.Equal(enseignantTuteurId, stage.EnseignantTuteurId);
        Assert.Equal("Issoufou Boubacar", stage.NomMaitreStage);
        Assert.Equal(20m, stage.NoteSur);
        Assert.Null(stage.NoteFinale);
    }

    [Fact]
    public void Constructeur_refuse_les_identifiants_obligatoires_vides()
    {
        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(),
            "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null, DateTime.Today, DateTime.Today.AddDays(20)));

        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid(),
            "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null, DateTime.Today, DateTime.Today.AddDays(20)));

        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Entreprise", null, "Thème", Guid.Empty, "Maître", null, null, DateTime.Today, DateTime.Today.AddDays(20)));
    }

    [Fact]
    public void Constructeur_refuse_entreprise_theme_ou_maitre_de_stage_vides()
    {
        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "  ", null, "Thème", Guid.NewGuid(), "Maître", null, null, DateTime.Today, DateTime.Today.AddDays(20)));

        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Entreprise", null, " ", Guid.NewGuid(), "Maître", null, null, DateTime.Today, DateTime.Today.AddDays(20)));

        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Entreprise", null, "Thème", Guid.NewGuid(), " ", null, null, DateTime.Today, DateTime.Today.AddDays(20)));
    }

    [Fact]
    public void Constructeur_refuse_une_date_de_fin_non_posterieure_a_la_date_de_debut()
    {
        Assert.Throws<DomainException>(() => new Stage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null,
            new DateTime(2026, 3, 10), new DateTime(2026, 3, 10)));
    }

    [Fact]
    public void Modifier_met_a_jour_les_champs_sans_toucher_eleve_classe_ou_bareme()
    {
        var stage = CreerStageValide();
        var eleveId = stage.EleveId;
        var classeId = stage.ClasseId;
        var nouveauTuteur = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        stage.Modifier(
            "Nouvelle Entreprise SARL", "Autre adresse", "Nouveau thème", nouveauTuteur,
            "Nouveau maître", "+227 91 11 11 11", "nouveau@entreprise.ne",
            new DateTime(2026, 4, 1), new DateTime(2026, 4, 30), 16.5m, "Très bon stagiaire.", maintenant);

        Assert.Equal("Nouvelle Entreprise SARL", stage.NomEntreprise);
        Assert.Equal(nouveauTuteur, stage.EnseignantTuteurId);
        Assert.Equal(16.5m, stage.NoteFinale);
        Assert.Equal("Très bon stagiaire.", stage.Appreciation);
        Assert.Equal(eleveId, stage.EleveId);
        Assert.Equal(classeId, stage.ClasseId);
        Assert.Equal(20m, stage.NoteSur);
        Assert.Equal(maintenant, stage.DateModification);
    }

    [Fact]
    public void Modifier_refuse_une_note_negative_ou_superieure_au_bareme()
    {
        var stage = CreerStageValide();

        Assert.Throws<DomainException>(() => stage.Modifier(
            "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null,
            DateTime.Today, DateTime.Today.AddDays(20), -1m, null, DateTime.UtcNow));

        Assert.Throws<DomainException>(() => stage.Modifier(
            "Entreprise", null, "Thème", Guid.NewGuid(), "Maître", null, null,
            DateTime.Today, DateTime.Today.AddDays(20), 21m, null, DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_le_stage()
    {
        var stage = CreerStageValide();
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        stage.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(stage.EstSupprime);
        Assert.Equal(maintenant, stage.SupprimeLe);
        Assert.Equal(utilisateurId, stage.SupprimeParId);
    }
}
