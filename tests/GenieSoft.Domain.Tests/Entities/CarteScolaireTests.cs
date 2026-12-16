using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Registre des cartes scolaires (RAPPORT.md §127.6-D, lot 2) : numéro sans compteur partagé, une seule carte valable par élève
/// et par année, transitions à sens unique.</summary>
public class CarteScolaireTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 25, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid EtablissementId = Guid.NewGuid();
    private static readonly Guid EleveId = Guid.NewGuid();
    private static readonly Guid InscriptionId = Guid.NewGuid();
    private static readonly Guid AnneeId = Guid.NewGuid();
    private static readonly Guid AuteurId = Guid.NewGuid();

    private static CarteScolaire Emettre(int rang = 1, string matricule = "CSB-0142") =>
        CarteScolaire.Emettre(EtablissementId, EleveId, InscriptionId, AnneeId, matricule, 2026, rang, AuteurId, Maintenant);

    [Fact]
    public void Emettre_compose_le_numero_avec_le_matricule_l_annee_et_le_rang()
    {
        var carte = Emettre();

        Assert.Equal("CSB-0142-26-1", carte.Numero);
        Assert.Equal(1, carte.Rang);
        Assert.Equal(StatutCarteScolaire.Valable, carte.Statut);
        Assert.Equal(Maintenant, carte.EmiseLe);
        Assert.Equal(AuteurId, carte.EmiseParId);
        Assert.Equal(EtablissementId, carte.EtablissementId);
        Assert.Equal(EleveId, carte.EleveId);
        Assert.Equal(InscriptionId, carte.InscriptionId);
        Assert.Equal(AnneeId, carte.AnneeScolaireId);
        Assert.Null(carte.MotifFinValidite);
        Assert.Null(carte.FinValiditeLe);
    }

    [Theory]
    [InlineData(2026, 3, "LTD-0587-26-3")]
    [InlineData(2100, 1, "LTD-0587-00-1")]
    [InlineData(2009, 2, "LTD-0587-09-2")]
    public void Le_numero_garde_deux_chiffres_pour_l_annee(int anneeDebut, int rang, string attendu)
    {
        Assert.Equal(attendu, CarteScolaire.ComposerNumero(" LTD-0587 ", anneeDebut, rang));
    }

    [Fact]
    public void Sans_matricule_la_carte_s_etablit_et_son_numero_est_son_code()
    {
        var carte = CarteScolaire.Emettre(EtablissementId, EleveId, InscriptionId, AnneeId, "  ", 2026, 1, AuteurId, Maintenant, "K7M2QX9P");

        Assert.Equal("K7M2QX9P", carte.Code);
        Assert.Equal("K7M2QX9P", carte.Numero);
    }

    [Fact]
    public void Emettre_garde_le_code_de_l_apercu_ou_en_tire_un_au_hasard()
    {
        var donne = CarteScolaire.Emettre(EtablissementId, EleveId, InscriptionId, AnneeId, "CSB-0142", 2026, 1, AuteurId, Maintenant, "K7M2QX9P");
        var tire = Emettre();

        Assert.Equal("K7M2QX9P", donne.Code);
        Assert.Equal("CSB-0142-26-1", donne.Numero);
        Assert.True(GenieSoft.Domain.Common.CodeVerificationCarte.EstCode(tire.Code!, 8));
    }

    [Theory]
    [InlineData("K7M2QX9")]
    [InlineData("K7M2QX0P")]
    [InlineData("k7m2qx9p")]
    public void Emettre_refuse_un_code_mal_forme(string code)
    {
        var erreur = Assert.Throws<DomainException>(() =>
            CarteScolaire.Emettre(EtablissementId, EleveId, InscriptionId, AnneeId, "CSB-0142", 2026, 1, AuteurId, Maintenant, code));

        Assert.Equal("Le code d'une carte compte 8 signes, sans 0, O, 1, I ni L.", erreur.Message);
    }

    [Fact]
    public void Emettre_refuse_un_rang_nul()
    {
        var erreur = Assert.Throws<DomainException>(() => Emettre(rang: 0));

        Assert.Equal("Le rang d'émission d'une carte commence à 1.", erreur.Message);
    }

    [Fact]
    public void Remplacer_met_fin_a_la_carte_avec_son_motif()
    {
        var carte = Emettre();
        var plusTard = Maintenant.AddDays(3);

        carte.Remplacer("  Carte abîmée  ", plusTard);

        Assert.Equal(StatutCarteScolaire.Remplacee, carte.Statut);
        Assert.Equal("Carte abîmée", carte.MotifFinValidite);
        Assert.Equal(plusTard, carte.FinValiditeLe);
        Assert.Equal(plusTard, carte.DateModification);
    }

    [Fact]
    public void Remplacer_exige_un_motif()
    {
        var carte = Emettre();

        var erreur = Assert.Throws<DomainException>(() => carte.Remplacer(" ", Maintenant));

        Assert.Equal("Indiquez le motif du remplacement.", erreur.Message);
        Assert.Equal(StatutCarteScolaire.Valable, carte.Statut);
    }

    [Fact]
    public void Le_motif_est_borne()
    {
        var carte = Emettre();

        var erreur = Assert.Throws<DomainException>(() => carte.Remplacer(new string('x', CarteScolaire.LongueurMotifMax + 1), Maintenant));

        Assert.Equal($"Le motif ne peut pas dépasser {CarteScolaire.LongueurMotifMax} caractères.", erreur.Message);
    }

    [Fact]
    public void DeclarerPerdue_met_fin_a_la_carte_sans_motif_obligatoire()
    {
        var carte = Emettre();

        carte.DeclarerPerdue(null, Maintenant);

        Assert.Equal(StatutCarteScolaire.Perdue, carte.Statut);
        Assert.Null(carte.MotifFinValidite);
        Assert.Equal(Maintenant, carte.FinValiditeLe);
    }

    [Fact]
    public void Une_carte_qui_n_est_plus_valable_ne_change_plus_de_statut()
    {
        var carte = Emettre();
        carte.DeclarerPerdue("Perdue en récréation", Maintenant);

        var erreur = Assert.Throws<DomainException>(() => carte.Remplacer("Erreur", Maintenant));
        Assert.Equal("La carte n° CSB-0142-26-1 n'est plus valable (déclarée perdue) : elle ne peut plus changer de statut.", erreur.Message);

        var remplacee = Emettre();
        remplacee.Remplacer("Erreur de nom", Maintenant);
        var erreur2 = Assert.Throws<DomainException>(() => remplacee.DeclarerPerdue(null, Maintenant));
        Assert.Equal("La carte n° CSB-0142-26-1 n'est plus valable (remplacée) : elle ne peut plus changer de statut.", erreur2.Message);
    }

    [Fact]
    public void Le_rang_suivant_compte_toutes_les_cartes_de_l_eleve_pour_l_annee()
    {
        var premiere = Emettre();
        premiere.Remplacer("Abîmée", Maintenant);
        var seconde = Emettre(rang: 2);
        var autreAnnee = CarteScolaire.Emettre(EtablissementId, EleveId, InscriptionId, Guid.NewGuid(), "CSB-0142", 2025, 4, AuteurId, Maintenant);

        Assert.Equal(1, CarteScolaire.RangSuivant([], EleveId, AnneeId));
        Assert.Equal(3, CarteScolaire.RangSuivant([premiere, seconde, autreAnnee], EleveId, AnneeId));
    }

    [Fact]
    public void La_carte_valable_est_retrouvee_parmi_les_cartes_de_l_eleve()
    {
        var premiere = Emettre();
        premiere.Remplacer("Abîmée", Maintenant);
        var seconde = Emettre(rang: 2);

        Assert.Same(seconde, CarteScolaire.CarteValable([premiere, seconde], EleveId, AnneeId));
        Assert.Null(CarteScolaire.CarteValable([premiere], EleveId, AnneeId));
    }
}
