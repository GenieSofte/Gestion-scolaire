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
    public void Constructeur_refuse_un_prenom_ou_nom_vide()
    {
        var statutId = Guid.NewGuid();
        var date = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "", "Souley", date, statutId));
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), "MAT-001", "Fatima", "", date, statutId));
    }

    // RAPPORT.md §221 : beaucoup d'élèves n'ont pas de matricule sur le terrain.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_eleve_peut_etre_enregistre_sans_matricule(string? matricule)
    {
        var eleve = new Eleve(Guid.NewGuid(), matricule, "Fatima", "Souley", new DateTime(2012, 3, 15), Guid.NewGuid());
        Assert.Null(eleve.NumeroMatricule);
    }

    [Fact]
    public void Le_matricule_est_enregistre_sans_espaces_autour_et_borne_a_50_caracteres()
    {
        var eleve = new Eleve(Guid.NewGuid(), "  0152 ", "Fatima", "Souley", new DateTime(2012, 3, 15), Guid.NewGuid());
        Assert.Equal("0152", eleve.NumeroMatricule);
        Assert.Throws<DomainException>(() => new Eleve(Guid.NewGuid(), new string('9', 51), "Fatima", "Souley", new DateTime(2012, 3, 15), Guid.NewGuid()));
    }

    [Fact]
    public void Corriger_le_matricule_garde_l_eleve_et_peut_l_ajouter_ou_le_retirer()
    {
        var eleve = new Eleve(Guid.NewGuid(), "0125", "Fatima", "Souley", new DateTime(2012, 3, 15), Guid.NewGuid());
        var id = eleve.Id;

        eleve.ChangerMatricule(" 0152 ", DateTime.UtcNow);
        Assert.Equal("0152", eleve.NumeroMatricule);
        Assert.Equal(id, eleve.Id);
        Assert.NotNull(eleve.DateModification);

        eleve.ChangerMatricule("", DateTime.UtcNow);
        Assert.Null(eleve.NumeroMatricule);
        Assert.Throws<DomainException>(() => eleve.ChangerMatricule(new string('9', 51), DateTime.UtcNow));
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

/// <summary>Couvre Lieu de naissance/Établissement précédent/Photo, ajoutés à
/// Modifier() le 2026-10-02 (RAPPORT.md §39.16) — jusqu'alors capturés une
/// seule fois au constructeur, jamais corrigeables ensuite. Mêmes bornes que
/// le constructeur, dupliquées à dessein (défense en profondeur, pas
/// seulement FluentValidation côté Application).</summary>
public class EleveModifierTests
{
    private static Eleve CreerEleve() =>
        new(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), Guid.NewGuid());

    [Fact]
    public void Modifier_met_a_jour_tous_les_champs_mutables_et_marque_modifie()
    {
        var eleve = CreerEleve();
        var maintenant = new DateTime(2026, 10, 2, 10, 0, 0, DateTimeKind.Utc);

        eleve.Modifier(
            "Aminata", "Souleymane", new DateTime(2012, 4, 1, 0, 0, 0, DateTimeKind.Utc), "F",
            "Niamey", "École primaire de Lamordé", "a1b2c3.jpg", "Quartier Boukoki, Niamey", maintenant);

        Assert.Equal("Aminata", eleve.Prenom);
        Assert.Equal("Souleymane", eleve.Nom);
        Assert.Equal("F", eleve.Sexe);
        Assert.Equal("Niamey", eleve.LieuNaissance);
        Assert.Equal("École primaire de Lamordé", eleve.EtablissementPrecedent);
        Assert.Equal("a1b2c3.jpg", eleve.PhotoNomFichier);
        Assert.Equal("Quartier Boukoki, Niamey", eleve.Adresse);
        Assert.Equal(maintenant, eleve.DateModification);
    }

    [Fact]
    public void Modifier_accepte_lieu_naissance_etablissement_precedent_et_photo_nuls()
    {
        var eleve = CreerEleve();

        eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow);

        Assert.Null(eleve.LieuNaissance);
        Assert.Null(eleve.EtablissementPrecedent);
        Assert.Null(eleve.PhotoNomFichier);
    }

    [Fact]
    public void Modifier_refuse_un_prenom_ou_nom_vide()
    {
        var eleve = CreerEleve();
        Assert.Throws<DomainException>(() => eleve.Modifier("", "Souley", eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "", eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_prenom_ou_nom_de_plus_de_100_caracteres()
    {
        var eleve = CreerEleve();
        var tropLong = new string('A', 101);
        Assert.Throws<DomainException>(() => eleve.Modifier(tropLong, "Souley", eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow));
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", tropLong, eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_sexe_de_plus_de_10_caracteres()
    {
        var eleve = CreerEleve();
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, new string('A', 11), null, null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_lieu_de_naissance_de_plus_de_100_caracteres()
    {
        var eleve = CreerEleve();
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, new string('A', 101), null, null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_etablissement_precedent_de_plus_de_150_caracteres()
    {
        var eleve = CreerEleve();
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, new string('A', 151), null, null, DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_nom_de_fichier_photo_de_plus_de_260_caracteres()
    {
        var eleve = CreerEleve();
        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, new string('A', 261), null, DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_conserve_l_adresse_et_la_laisse_vide_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var dateNaissance = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var sansAdresse = new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", dateNaissance, statutId);
        var avecAdresse = new Eleve(etablissementId, "MAT-002", "Fatima", "Souley", dateNaissance, statutId, adresse: "Quartier Boukoki, Niamey");

        Assert.Null(sansAdresse.Adresse);
        Assert.Equal("Quartier Boukoki, Niamey", avecAdresse.Adresse);
    }

    [Fact]
    public void Constructeur_accepte_une_adresse_de_250_caracteres_et_refuse_251()
    {
        var etablissementId = Guid.NewGuid();
        var statutId = Guid.NewGuid();
        var dateNaissance = new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        var limite = new Eleve(etablissementId, "MAT-001", "Fatima", "Souley", dateNaissance, statutId, adresse: new string('A', 250));

        Assert.Equal(250, limite.Adresse!.Length);
        Assert.Throws<DomainException>(() => new Eleve(etablissementId, "MAT-002", "Fatima", "Souley", dateNaissance, statutId, adresse: new string('A', 251)));
    }

    [Fact]
    public void Modifier_remplace_puis_efface_l_adresse()
    {
        var eleve = CreerEleve();

        eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, null, "Quartier Boukoki, Niamey", DateTime.UtcNow);
        Assert.Equal("Quartier Boukoki, Niamey", eleve.Adresse);

        eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, null, null, DateTime.UtcNow);
        Assert.Null(eleve.Adresse);
    }

    [Fact]
    public void Modifier_refuse_une_adresse_de_plus_de_250_caracteres_sans_rien_changer()
    {
        var eleve = CreerEleve();
        eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, null, "Quartier Boukoki, Niamey", DateTime.UtcNow);

        Assert.Throws<DomainException>(() => eleve.Modifier("Fatima", "Souley", eleve.DateNaissance, null, null, null, null, new string('A', 251), DateTime.UtcNow));

        Assert.Equal("Quartier Boukoki, Niamey", eleve.Adresse);
    }
}
