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
    public void ChangerStatut_met_a_jour_le_statut()
    {
        var autorisation = new AutorisationSortie(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow, "Mme Diallo");
        var maintenant = DateTime.UtcNow;

        autorisation.ChangerStatut(StatutAutorisationSortie.Approuvee, maintenant);

        Assert.Equal(StatutAutorisationSortie.Approuvee, autorisation.Statut);
        Assert.Equal(maintenant, autorisation.DateModification);
    }
}
