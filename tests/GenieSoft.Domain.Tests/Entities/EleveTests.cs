using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EleveTests
{
    [Fact]
    public void Constructeur_cree_un_eleve_actif_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var dateNaissance = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var eleve = new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", dateNaissance, statutId);

        Assert.NotEqual(Guid.Empty, eleve.Id);
        Assert.Equal(etablissementId, eleve.EtablissementId);
        Assert.Equal("MAT-001", eleve.NumeroMatricule);
        Assert.Equal("Fatima", eleve.Prenom);
        Assert.Equal("Souley", eleve.Nom);
        Assert.Equal(dateNaissance, eleve.DateNaissance);
        Assert.Equal(statutId, eleve.StatutEleveId);
        Assert.True(eleve.Actif);
        Assert.Null(eleve.Sexe);
    }

    [Fact]
    public void Constructeur_normalise_la_date_de_naissance_en_kind_utc_quel_que_soit_le_kind_recu()
    {
        var dateNaissance = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Unspecified);

        var eleve = new Eleve(Guid.NewGuid(), "MAT-002", "Amadou", "Ibrahim", dateNaissance, Guid.NewGuid());

        Assert.Equal(DateTimeKind.Utc, eleve.DateNaissance.Kind);
        Assert.Equal(dateNaissance.Ticks, eleve.DateNaissance.Ticks);
    }

    [Fact]
    public void Constructeur_refuse_un_numero_matricule_prenom_ou_nom_vide()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "", "Fatima", "Souley", date, statutId));
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "", "Souley", date, statutId));
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "", date, statutId));
    }

    [Fact]
    public void Constructeur_refuse_un_statut_eleve_vide()
    {
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", date, Guid.Empty));
    }

    [Fact]
    public void Constructeur_refuse_un_numero_matricule_de_plus_de_50_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var matriculeTropLong = new string('A', 51);

        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), matriculeTropLong, "Fatima", "Souley", date, statutId));
    }

    [Fact]
    public void Constructeur_accepte_un_numero_matricule_de_exactement_50_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var matriculeLimite = new string('A', 50);

        var eleve = new Eleve(Guid.NewGuid(), matriculeLimite, "Fatima", "Souley", date, statutId);

        Assert.Equal(matriculeLimite, eleve.NumeroMatricule);
    }

    [Fact]
    public void Constructeur_refuse_un_prenom_de_plus_de_100_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var prenomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", prenomTropLong, "Souley", date, statutId));
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_plus_de_100_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var nomTropLong = new string('A', 101);

        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", nomTropLong, date, statutId));
    }

    [Fact]
    public void Constructeur_refuse_un_sexe_de_plus_de_10_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var sexeTropLong = new string('A', 11);

        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", date, statutId, sexeTropLong));
    }

    [Fact]
    public void Constructeur_accepte_un_sexe_de_exactement_10_caracteres()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        var sexeLimite = new string('A', 10);

        var eleve = new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", date, statutId, sexeLimite);

        Assert.Equal(sexeLimite, eleve.Sexe);
    }

    [Fact]
    public void Constructeur_avec_id_explicite_conserve_lidentifiant_fourni()
    {
        var idImpose = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var eleve = new Eleve(idImpose, Guid.NewGuid(), "MAT-003", "Aminata", "Souleymane", date, Guid.NewGuid());

        Assert.Equal(idImpose, eleve.Id);
    }
}

public class EleveChangerStatutTests
{
    [Fact]
    public void ChangerStatut_met_a_jour_le_statut_et_marque_modifie()
    {
        var ancienStatutId = Guid.NewGuid();
        var nouveauStatutId = Guid.NewGuid();
        var eleve = new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), ancienStatutId);
        var maintenant = new DateTime(2026, 9, 6, 10, 0, 0, DateTimeKind.Utc);

        eleve.ChangerStatut(nouveauStatutId, compteCommeActif: true, maintenant);

        Assert.Equal(nouveauStatutId, eleve.StatutEleveId);
        Assert.Equal(maintenant, eleve.DateModification);
    }

    [Fact]
    public void ChangerStatut_refuse_un_nouveauStatutId_vide()
    {
        var eleve = new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());

        Assert.Throws<DomainException>(() => eleve.ChangerStatut(Guid.Empty, compteCommeActif: true, DateTime.UtcNow));
    }

    /// <summary>Corrige un bug réel trouvé en revue (RAPPORT.md §39) :
    /// ChangerStatut ne touchait jamais Actif, qui restait figé à true pour
    /// toujours — un élève "désactivé" restait "Actif" dans toutes les
    /// listes. Actif doit désormais suivre CompteCommeActif du NOUVEAU
    /// statut, dans les deux sens (vers faux ET de retour vers vrai).</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ChangerStatut_met_a_jour_Actif_selon_compteCommeActif(bool actifInitial, bool compteCommeActifDuNouveauStatut)
    {
        var eleve = new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());
        if (!actifInitial)
            eleve.ChangerStatut(Guid.NewGuid(), compteCommeActif: false, DateTime.UtcNow);

        eleve.ChangerStatut(Guid.NewGuid(), compteCommeActifDuNouveauStatut, DateTime.UtcNow);

        Assert.Equal(compteCommeActifDuNouveauStatut, eleve.Actif);
    }
}
