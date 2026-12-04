using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests;

/// <summary>Travail 12d : préparation de l'année suivante.</summary>
public class PassageAnneeTests
{
    private static readonly Guid Ecole = Guid.NewGuid();

    private static (AnneeScolaire Source, List<Classe> Classes, List<PeriodeNotation> Periodes) Jeu()
    {
        var source = new AnneeScolaire(Ecole, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
        var classes = new List<Classe>
        {
            new(Ecole, "6e A", Guid.NewGuid(), source.Id, Cycle.College, TypeEnseignement.General, capacite: 40, salle: "S1"),
            new(Ecole, "Autre année", Guid.NewGuid(), Guid.NewGuid(), Cycle.College, TypeEnseignement.General),
        };
        var periodes = new List<PeriodeNotation>
        {
            new(Ecole, source.Id, "Trimestre 1", new DateTime(2026, 9, 1), new DateTime(2026, 12, 20)),
            new(Ecole, source.Id, "Trimestre 3", new DateTime(2027, 4, 1), new DateTime(2027, 7, 15)),
        };
        return (source, classes, periodes);
    }

    [Fact]
    public void Prepare_une_annee_en_preparation_avec_les_classes_vides_et_les_periodes_decalees()
    {
        var (source, classes, periodes) = Jeu();

        var r = PassageAnnee.Preparer(source, classes, periodes, [source], " 2027-2028 ", new DateTime(2027, 9, 1), new DateTime(2028, 7, 10));

        Assert.Equal(StatutAnneeScolaire.EnPreparation, r.Annee.Statut);
        Assert.Equal("2027-2028", r.Annee.Libelle);
        var classe = Assert.Single(r.Classes);
        Assert.Equal(("6e A", 40, "S1", r.Annee.Id), (classe.Nom, classe.Capacite, classe.Salle, classe.AnneeScolaireId));
        Assert.Equal(new DateTime(2027, 9, 1), r.Periodes[0].DateDebut.Date);
        Assert.Equal(new DateTime(2028, 7, 10), r.Periodes[1].DateFin.Date); // bornée à la fin de la nouvelle année
        Assert.All(r.Periodes, p => Assert.Equal(r.Annee.Id, p.AnneeScolaireId));
    }

    [Fact]
    public void Refuse_une_annee_qui_chevauche_une_annee_existante()
    {
        var (source, classes, periodes) = Jeu();
        Assert.Throws<DomainException>(() =>
            PassageAnnee.Preparer(source, classes, periodes, [source], "2027-2028", new DateTime(2027, 6, 1), new DateTime(2028, 6, 30)));
    }
}
