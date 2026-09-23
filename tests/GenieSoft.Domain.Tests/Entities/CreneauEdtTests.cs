using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class CreneauEdtTests
{
    private static (Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId) NouveauxIdentifiants() =>
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Constructeur_cree_un_creneau_valide()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            jourSemaine: 1, heureDebut: TimeSpan.FromHours(8), heureFin: TimeSpan.FromHours(9), salle: "Salle 12");

        Assert.NotEqual(Guid.Empty, creneau.Id);
        Assert.Equal(etablissementId, creneau.EtablissementId);
        Assert.Equal(classeId, creneau.ClasseId);
        Assert.Equal(matiereId, creneau.MatiereId);
        Assert.Equal(enseignantId, creneau.EnseignantId);
        Assert.Equal(anneeScolaireId, creneau.AnneeScolaireId);
        Assert.Equal(1, creneau.JourSemaine);
        Assert.Equal(TimeSpan.FromHours(8), creneau.HeureDebut);
        Assert.Equal(TimeSpan.FromHours(9), creneau.HeureFin);
        Assert.Equal("Salle 12", creneau.Salle);
        Assert.Null(creneau.DateModification);
    }

    [Fact]
    public void Constructeur_accepte_une_salle_nulle()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Assert.Null(creneau.Salle);
    }

    [Fact]
    public void Constructeur_refuse_une_classe_vide()
    {
        var (etablissementId, _, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, Guid.Empty, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }

    [Fact]
    public void Constructeur_refuse_une_matiere_vide()
    {
        var (etablissementId, classeId, _, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, Guid.Empty, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }

    [Fact]
    public void Constructeur_refuse_un_enseignant_vide()
    {
        var (etablissementId, classeId, matiereId, _, anneeScolaireId) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, matiereId, Guid.Empty, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }

    [Fact]
    public void Constructeur_refuse_une_annee_scolaire_vide()
    {
        var (etablissementId, classeId, matiereId, enseignantId, _) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, Guid.Empty,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void Constructeur_refuse_un_jour_de_semaine_hors_plage(int jourSemaineInvalide)
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            jourSemaineInvalide, TimeSpan.FromHours(8), TimeSpan.FromHours(9)));
    }

    [Fact]
    public void Constructeur_refuse_une_heure_de_fin_non_posterieure_a_lheure_de_debut()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(9), TimeSpan.FromHours(9)));
    }

    [Fact]
    public void Constructeur_accepte_une_salle_de_exactement_100_caracteres()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var salle = new string('a', 100);

        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), salle);

        Assert.Equal(salle, creneau.Salle);
    }

    [Fact]
    public void Constructeur_refuse_une_salle_de_101_caracteres()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var salle = new string('a', 101);

        Assert.Throws<DomainException>(() => new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), salle));
    }

    [Fact]
    public void Modifier_accepte_une_salle_de_exactement_100_caracteres()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var salle = new string('a', 100);

        creneau.Modifier(matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), salle, DateTime.UtcNow);

        Assert.Equal(salle, creneau.Salle);
    }

    [Fact]
    public void Modifier_refuse_une_salle_de_101_caracteres()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
        var salle = new string('a', 101);

        Assert.Throws<DomainException>(() => creneau.Modifier(matiereId, enseignantId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), salle, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_met_a_jour_les_champs_modifiables_et_marque_la_date_de_modification()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 12");
        var nouvelEnseignantId = Guid.NewGuid();
        var nouvelleMatiereId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        creneau.Modifier(nouvelleMatiereId, nouvelEnseignantId, 2, TimeSpan.FromHours(10), TimeSpan.FromHours(11), "Salle 7", maintenant);

        Assert.Equal(nouvelleMatiereId, creneau.MatiereId);
        Assert.Equal(nouvelEnseignantId, creneau.EnseignantId);
        Assert.Equal(2, creneau.JourSemaine);
        Assert.Equal(TimeSpan.FromHours(10), creneau.HeureDebut);
        Assert.Equal(TimeSpan.FromHours(11), creneau.HeureFin);
        Assert.Equal("Salle 7", creneau.Salle);
        Assert.Equal(maintenant, creneau.DateModification);
        // ClasseId and AnneeScolaireId are immutable — Modifier has no parameter for them
        Assert.Equal(classeId, creneau.ClasseId);
        Assert.Equal(anneeScolaireId, creneau.AnneeScolaireId);
    }

    [Fact]
    public void Modifier_refuse_un_jour_de_semaine_hors_plage()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Assert.Throws<DomainException>(() => creneau.Modifier(matiereId, enseignantId, 0, TimeSpan.FromHours(8), TimeSpan.FromHours(9), null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_une_heure_de_fin_non_posterieure_a_lheure_de_debut()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = NouveauxIdentifiants();
        var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
            1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Assert.Throws<DomainException>(() => creneau.Modifier(matiereId, enseignantId, 1, TimeSpan.FromHours(9), TimeSpan.FromHours(9), null, DateTime.UtcNow));
    }
}
