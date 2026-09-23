using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class AutorisationSortieTests
{
    [Fact]
    public void Constructeur_cree_une_autorisation_valide_avec_statut_en_attente()
    {
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo");

        Assert.NotEqual(Guid.Empty, autorisation.Id);
        Assert.Equal("Mme Diallo", autorisation.NomPersonneAutorisee);
        Assert.Equal(StatutAutorisationSortie.EnAttente, autorisation.Statut);
    }

    [Fact]
    public void Constructeur_accepte_les_champs_optionnels()
    {
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo",
            heureDebut: TimeSpan.FromHours(14), heureFin: TimeSpan.FromHours(16), motif: "Rendez-vous médical",
            telephonePersonneAutorisee: "90000000", consentementParentPapier: true, enregistrePar: Guid.NewGuid());

        Assert.Equal(TimeSpan.FromHours(14), autorisation.HeureDebut);
        Assert.Equal(TimeSpan.FromHours(16), autorisation.HeureFin);
        Assert.Equal("Rendez-vous médical", autorisation.Motif);
        Assert.True(autorisation.ConsentementParentPapier);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new AutorisationSortie(Guid.NewGuid(), Guid.Empty, DateTime.UtcNow, "Mme Diallo"));
    }

    [Fact]
    public void Constructeur_refuse_nom_personne_autorisee_vide()
    {
        Assert.Throws<DomainException>(() => new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, ""));
    }

    [Fact]
    public void Constructeur_accepte_un_motif_de_exactement_500_caracteres()
    {
        var motif = new string('a', 500);
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo", motif: motif);
        Assert.Equal(motif, autorisation.Motif);
    }

    [Fact]
    public void Constructeur_refuse_un_motif_de_501_caracteres()
    {
        var motif = new string('a', 501);
        Assert.Throws<DomainException>(() => new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo", motif: motif));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_personne_autorisee_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, nom);
        Assert.Equal(nom, autorisation.NomPersonneAutorisee);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_personne_autorisee_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, nom));
    }

    [Fact]
    public void Constructeur_accepte_un_telephone_de_exactement_30_caracteres()
    {
        var telephone = new string('9', 30);
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo", telephonePersonneAutorisee: telephone);
        Assert.Equal(telephone, autorisation.TelephonePersonneAutorisee);
    }

    [Fact]
    public void Constructeur_refuse_un_telephone_de_31_caracteres()
    {
        var telephone = new string('9', 31);
        Assert.Throws<DomainException>(() => new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo", telephonePersonneAutorisee: telephone));
    }

    [Fact]
    public void ChangerStatut_met_a_jour_le_statut()
    {
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo");
        var maintenant = DateTime.UtcNow;

        autorisation.ChangerStatut(StatutAutorisationSortie.Approuvee, maintenant);

        Assert.Equal(StatutAutorisationSortie.Approuvee, autorisation.Statut);
        Assert.Equal(maintenant, autorisation.DateModification);
    }
}
