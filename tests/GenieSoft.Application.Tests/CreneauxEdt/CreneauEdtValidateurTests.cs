using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Application.Tests.CreneauxEdt;

public class CreneauEdtValidateurTests
{
    private static CreneauEdt NouveauCreneau(Guid etablissementId, Guid classeId, Guid enseignantId, Guid anneeScolaireId,
        int jourSemaine, TimeSpan heureDebut, TimeSpan heureFin) =>
        new(etablissementId, classeId, Guid.NewGuid(), enseignantId, anneeScolaireId, jourSemaine, heureDebut, heureFin);

    [Fact]
    public void Naccepte_aucun_conflit_quand_aucun_creneau_existant()
    {
        Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            Array.Empty<CreneauEdt>(), Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid(),
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
        // Ne lève rien : succès implicite.
    }

    [Fact]
    public void Leve_une_exception_si_le_meme_enseignant_a_un_creneau_chevauchant_le_meme_jour()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, Guid.NewGuid(), enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Assert.Throws<DomainException>(() => Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, Guid.NewGuid(), enseignantId, 1, anneeScolaireId,
            new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), null));
    }

    [Fact]
    public void Leve_une_exception_si_la_meme_classe_a_un_creneau_chevauchant_le_meme_jour()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, classeId, Guid.NewGuid(), anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Assert.Throws<DomainException>(() => Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, classeId, Guid.NewGuid(), 1, anneeScolaireId,
            new TimeSpan(8, 30, 0), new TimeSpan(9, 30, 0), null));
    }

    [Fact]
    public void Naccepte_aucun_conflit_si_le_jour_de_la_semaine_differe()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, Guid.NewGuid(), enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, Guid.NewGuid(), enseignantId, 2, anneeScolaireId,
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
    }

    [Fact]
    public void Naccepte_aucun_conflit_si_lannee_scolaire_differe()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, Guid.NewGuid(), enseignantId, Guid.NewGuid(), 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, Guid.NewGuid(), enseignantId, 1, Guid.NewGuid(),
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), null);
    }

    [Fact]
    public void Naccepte_aucun_conflit_si_les_horaires_sont_seulement_adjacents()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, Guid.NewGuid(), enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        // Le nouveau créneau commence exactement quand l'existant se termine : pas de chevauchement.
        Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, Guid.NewGuid(), enseignantId, 1, anneeScolaireId,
            TimeSpan.FromHours(9), TimeSpan.FromHours(10), null);
    }

    [Fact]
    public void Exclut_le_creneau_indique_de_la_verification_lors_dune_modification()
    {
        var etablissementId = Guid.NewGuid();
        var enseignantId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, Guid.NewGuid(), enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));

        // Le créneau existant chevauche lui-même par construction — mais on l'exclut explicitement (cas d'une modification).
        Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, Guid.NewGuid(), enseignantId, 1, anneeScolaireId,
            TimeSpan.FromHours(8), TimeSpan.FromHours(9), existant.Id);
    }

    [Fact]
    public void Leve_une_exception_si_le_chevauchement_est_partiel()
    {
        var etablissementId = Guid.NewGuid();
        var classeId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var existant = NouveauCreneau(etablissementId, classeId, Guid.NewGuid(), anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(10));

        // Le nouveau créneau commence avant la fin de l'existant et se termine après : chevauchement partiel.
        Assert.Throws<DomainException>(() => Application.CreneauxEdt.CreneauEdtValidateur.VerifierAbsenceDeConflit(
            new[] { existant }, classeId, Guid.NewGuid(), 1, anneeScolaireId,
            TimeSpan.FromHours(9), TimeSpan.FromHours(11), null));
    }
}
