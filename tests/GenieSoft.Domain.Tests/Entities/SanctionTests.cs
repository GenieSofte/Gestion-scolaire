using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class SanctionTests
{
    [Fact]
    public void Constructeur_cree_une_sanction_valide_avec_statut_proposee()
    {
        var decidePar = Guid.NewGuid();
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), decidePar: decidePar);

        Assert.NotEqual(Guid.Empty, sanction.Id);
        Assert.Equal(StatutSanction.Proposee, sanction.Statut);
        Assert.Equal(decidePar, sanction.DecidePar);
        Assert.Null(sanction.ValidePar);
        Assert.Null(sanction.MotifAnnulation);
    }

    [Fact]
    public void Constructeur_refuse_incident_vide()
    {
        Assert.Throws<DomainException>(() => new Sanction(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_type_sanction_vide()
    {
        Assert.Throws<DomainException>(() => new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void ChangerStatut_vers_validee_renseigne_valide_par()
    {
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var validePar = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        sanction.ChangerStatut(StatutSanction.Validee, maintenant, validePar: validePar);

        Assert.Equal(StatutSanction.Validee, sanction.Statut);
        Assert.Equal(validePar, sanction.ValidePar);
        Assert.Equal(maintenant, sanction.DateModification);
    }

    [Fact]
    public void ChangerStatut_vers_annulee_renseigne_motif_annulation()
    {
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        sanction.ChangerStatut(StatutSanction.Annulee, DateTime.UtcNow, motifAnnulation: "Erreur de saisie");

        Assert.Equal(StatutSanction.Annulee, sanction.Statut);
        Assert.Equal("Erreur de saisie", sanction.MotifAnnulation);
    }

    [Fact]
    public void ChangerStatut_vers_en_cours_ne_touche_ni_valide_par_ni_motif_annulation()
    {
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        sanction.ChangerStatut(StatutSanction.EnCours, DateTime.UtcNow);

        Assert.Equal(StatutSanction.EnCours, sanction.Statut);
        Assert.Null(sanction.ValidePar);
        Assert.Null(sanction.MotifAnnulation);
    }

    [Fact]
    public void ChangerStatut_accepte_un_motif_annulation_de_exactement_500_caracteres()
    {
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var motif = new string('a', 500);

        sanction.ChangerStatut(StatutSanction.Annulee, DateTime.UtcNow, motifAnnulation: motif);

        Assert.Equal(motif, sanction.MotifAnnulation);
    }

    [Fact]
    public void ChangerStatut_refuse_un_motif_annulation_de_501_caracteres()
    {
        var sanction = new Sanction(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var motif = new string('a', 501);

        Assert.Throws<DomainException>(() => sanction.ChangerStatut(StatutSanction.Annulee, DateTime.UtcNow, motifAnnulation: motif));
    }
}
