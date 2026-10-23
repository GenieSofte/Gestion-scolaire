using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Tests.Bulletins;

/// <summary>Quel modèle de bulletin s'applique à un niveau (RAPPORT.md §119) : celui du niveau, sinon celui de l'établissement,
/// sinon celui de GénieSchool, sinon le modèle intégré ; et la catégorie / nature enregistrées de ClassementProvisoire.</summary>
public class ChoixModeleBulletinTests
{
    private static readonly Guid Ecole = Guid.NewGuid();

    private static ModeleCandidat Modele(
        Guid? famille = null, int version = 1, bool systeme = false, Guid? etablissement = null, bool parDefaut = false,
        bool archive = false, DefinitionModeleBulletin? definition = null)
    {
        var id = Guid.NewGuid();
        return new ModeleCandidat(
            id, famille ?? id, version, systeme, systeme ? null : etablissement ?? Ecole, parDefaut, archive,
            definition ?? ModelesBulletinPrets.CollegeLycee);
    }

    [Fact]
    public void Le_modele_du_niveau_gagne_sur_les_modeles_par_defaut()
    {
        var famille = Guid.NewGuid();
        var duNiveau = Modele(famille, definition: ModelesBulletinPrets.FormationProfessionnelle);
        var resultat = ChoixModeleBulletin.Resoudre(famille, Ecole, [Modele(parDefaut: true), Modele(systeme: true, parDefaut: true), duNiveau]);

        Assert.Equal(OrigineModeleBulletin.Niveau, resultat.Origine);
        Assert.Equal(duNiveau.Id, resultat.GabaritId);
        Assert.Equal(DispositionBulletin.Professionnelle, resultat.Definition.Presentation.Disposition);
    }

    [Fact]
    public void Un_niveau_suit_la_derniere_version_non_archivee_de_sa_famille()
    {
        var famille = Guid.NewGuid();
        var v1 = Modele(famille, version: 1, archive: true);
        var v2 = Modele(famille, version: 2);
        var v3 = Modele(famille, version: 3, archive: true);

        var resultat = ChoixModeleBulletin.Resoudre(famille, Ecole, [v1, v3, v2]);

        Assert.Equal(v2.Id, resultat.GabaritId);
        Assert.Equal(2, resultat.Version);
    }

    [Fact]
    public void Sans_modele_de_niveau_on_prend_le_modele_par_defaut_de_l_etablissement_avant_celui_de_GenieSchool()
    {
        var etablissement = Modele(parDefaut: true);
        var systeme = Modele(systeme: true, parDefaut: true);

        var resultat = ChoixModeleBulletin.Resoudre(null, Ecole, [systeme, etablissement]);

        Assert.Equal(OrigineModeleBulletin.EtablissementParDefaut, resultat.Origine);
        Assert.Equal(etablissement.Id, resultat.GabaritId);
    }

    [Fact]
    public void Une_famille_inconnue_retombe_sur_le_modele_par_defaut()
    {
        var systeme = Modele(systeme: true, parDefaut: true);

        var resultat = ChoixModeleBulletin.Resoudre(Guid.NewGuid(), Ecole, [systeme]);

        Assert.Equal(OrigineModeleBulletin.SystemeParDefaut, resultat.Origine);
        Assert.Equal(systeme.Id, resultat.GabaritId);
    }

    [Fact]
    public void Un_modele_archive_illisible_ou_d_une_autre_ecole_n_est_jamais_choisi()
    {
        var famille = Guid.NewGuid();
        var archive = Modele(famille, archive: true, parDefaut: true);
        var illisible = new ModeleCandidat(Guid.NewGuid(), famille, 5, false, Ecole, true, false, null);
        var autreEcole = Modele(famille, version: 9, etablissement: Guid.NewGuid(), parDefaut: true);

        var resultat = ChoixModeleBulletin.Resoudre(famille, Ecole, [archive, illisible, autreEcole]);

        Assert.Equal(OrigineModeleBulletin.Integre, resultat.Origine);
        Assert.Null(resultat.GabaritId);
    }

    [Fact]
    public void Aucun_modele_donne_le_modele_college_lycee_integre()
    {
        var resultat = ChoixModeleBulletin.Resoudre(null, Ecole, []);

        Assert.Equal(OrigineModeleBulletin.Integre, resultat.Origine);
        Assert.Same(ModelesBulletinPrets.CollegeLycee, resultat.Definition);
    }

    [Fact]
    public void La_disposition_du_modele_professionnel_survit_a_l_enregistrement_en_JSON()
    {
        var relu = DefinitionModeleBulletin.Lire(ModelesBulletinPrets.FormationProfessionnelle.Serialiser());

        Assert.NotNull(relu);
        Assert.Equal(DispositionBulletin.Professionnelle, relu.Presentation.Disposition);
        Assert.Equal(DispositionBulletin.CollegeLycee, DefinitionModeleBulletin.Lire(ModelesBulletinPrets.CollegeLycee.Serialiser())!.Presentation.Disposition);
    }

    [Fact]
    public void Un_modele_enregistre_avant_la_disposition_reste_un_modele_college_lycee()
    {
        // JSON d'un modèle enregistré avant ce champ : pas de « Disposition ».
        var sansDisposition = ModelesBulletinPrets.CollegeLycee.Serialiser().Replace(",\"Disposition\":\"CollegeLycee\"", string.Empty);
        Assert.DoesNotContain("Disposition", sansDisposition);

        var relu = DefinitionModeleBulletin.Lire(sansDisposition);

        Assert.NotNull(relu);
        Assert.Equal(DispositionBulletin.CollegeLycee, relu.Presentation.Disposition);
    }

    [Theory]
    [InlineData(CategorieEvaluation.Composition, "DEV1", "Devoir", CategorieEvaluation.Composition)]
    [InlineData(CategorieEvaluation.Pratique, "COMP", "Composition", CategorieEvaluation.Pratique)]
    [InlineData(CategorieEvaluation.Autre, "COMP1", "Composition 1", CategorieEvaluation.Composition)]
    [InlineData(CategorieEvaluation.Autre, "ZZZ", "Inconnu", CategorieEvaluation.Devoir)]
    public void La_categorie_enregistree_gagne_et_Autre_se_deduit_du_nom(
        CategorieEvaluation enregistree, string code, string libelle, CategorieEvaluation attendue) =>
        Assert.Equal(attendue, ClassementProvisoire.Categorie(enregistree, code, libelle));

    [Theory]
    [InlineData(NatureMatiere.Facultative, "Conduite", NatureMatiere.Facultative)]
    [InlineData(NatureMatiere.Conduite, "Maths", NatureMatiere.Conduite)]
    [InlineData(NatureMatiere.Normale, "Conduite", NatureMatiere.Conduite)]
    [InlineData(NatureMatiere.Normale, "Maths", NatureMatiere.Normale)]
    public void La_nature_enregistree_gagne_et_Normale_se_deduit_du_nom(NatureMatiere enregistree, string nom, NatureMatiere attendue) =>
        Assert.Equal(attendue, ClassementProvisoire.Nature(enregistree, nom));
}
