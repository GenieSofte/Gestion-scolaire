using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class InscriptionTests
{
    [Fact]
    public void Constructeur_cree_une_inscription_provisoire_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var anneeScolaireId = Guid.NewGuid();
        var classeId = Guid.NewGuid();

        var inscription = new Inscription(etablissementId, eleveId, anneeScolaireId, classeId, TypeInscription.Nouvelle);

        Assert.NotEqual(Guid.Empty, inscription.Id);
        Assert.Equal(eleveId, inscription.EleveId);
        Assert.Equal(anneeScolaireId, inscription.AnneeScolaireId);
        Assert.Equal(classeId, inscription.ClasseId);
        Assert.Equal(TypeInscription.Nouvelle, inscription.TypeInscription);
        Assert.Equal(StatutInscription.Provisoire, inscription.StatutInscription);
        Assert.Null(inscription.DateValidation);
        Assert.Null(inscription.ValidePar);
    }

    [Fact]
    public void Constructeur_accepte_une_date_de_validation_et_normalise_son_kind_en_utc()
    {
        var dateValidation = new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Unspecified);
        var validePar = Guid.NewGuid();

        var inscription = new Inscription(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TypeInscription.Reinscription, dateValidation, validePar);

        Assert.Equal(DateTimeKind.Utc, inscription.DateValidation!.Value.Kind);
        Assert.Equal(dateValidation.Ticks, inscription.DateValidation.Value.Ticks);
        Assert.Equal(validePar, inscription.ValidePar);
    }

    [Fact]
    public void Constructeur_refuse_un_identifiant_obligatoire_vide()
    {
        var etablissementId = Guid.NewGuid();
        var valide = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new Inscription(etablissementId, Guid.Empty, valide, valide, TypeInscription.Nouvelle));
        Assert.Throws<DomainException>(() => new Inscription(etablissementId, valide, Guid.Empty, valide, TypeInscription.Nouvelle));
        Assert.Throws<DomainException>(() => new Inscription(etablissementId, valide, valide, Guid.Empty, TypeInscription.Nouvelle));
    }

    [Fact]
    public void ChangerClasse_garde_la_meme_inscription_et_refuse_la_meme_classe()
    {
        var avant = Guid.NewGuid();
        var inscription = new Inscription(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), avant, TypeInscription.Nouvelle);
        var id = inscription.Id;
        var apres = Guid.NewGuid();

        inscription.ChangerClasse(apres, DateTime.UtcNow);

        Assert.Equal(id, inscription.Id);
        Assert.Equal(apres, inscription.ClasseId);
        Assert.Equal("L'élève est déjà dans cette classe : choisissez une autre classe.",
            Assert.Throws<DomainException>(() => inscription.ChangerClasse(apres, DateTime.UtcNow)).Message);
        Assert.Throws<DomainException>(() => inscription.ChangerClasse(Guid.Empty, DateTime.UtcNow));
    }
}
