using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Vérifier une carte (RAPPORT.md §127.7, lot 6) : chaque verdict, par le QR (douchette) ou par la saisie à la main.</summary>
public class VerificationCarteScolaireTests
{
    private const string Cle = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
    private const string Numero = "CSB-0142 · 26 · 1";

    private static readonly AnneeScolaireApiDto Annee = new(Guid.NewGuid(), "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 1));
    private static readonly AnneeScolaireApiDto AnneePassee = new(Guid.NewGuid(), "2025-2026", new DateTime(2025, 9, 1), new DateTime(2026, 7, 1));
    private static readonly EleveApiDto Aichatou = ConstructeurCarteScolaireTests.Aichatou();
    private static readonly ClasseApiDto Classe = new(Guid.NewGuid(), "4e B", Guid.NewGuid(), null, Annee.Id, 40, CycleApi.College, TypeEnseignementApi.General, null);

    private static CarteScolaireLigne Carte(string numero = Numero, StatutCarteScolaire statut = StatutCarteScolaire.Valable, int rang = 1,
        AnneeScolaireApiDto? annee = null) =>
        new(Guid.NewGuid(), Aichatou.Id, (annee ?? Annee).Id, rang, numero, statut, new DateTime(2026, 10, 1), "Moussa Garba",
            statut == StatutCarteScolaire.Valable ? null : "Perte", statut == StatutCarteScolaire.Valable ? null : new DateTime(2026, 10, 20, 12, 0, 0));

    private static DonneesVerificationCarte Donnees(string? cle = Cle, params CarteScolaireLigne[] cartes) =>
        new(cle, cartes, [Aichatou],
            [new InscriptionApiDto(Guid.NewGuid(), Aichatou.Id, Annee.Id, Classe.Id, TypeInscriptionApi.Nouvelle, StatutInscriptionApi.Definitive)],
            [Classe], [Annee, AnneePassee], new DateTime(2026, 10, 27));

    [Fact]
    public void Une_carte_valable_lue_par_la_douchette_montre_l_eleve_enregistre()
    {
        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero), Donnees(cartes: Carte()));

        Assert.Equal(EtatVerification.Valable, verdict.Etat);
        Assert.Equal("Carte authentique", verdict.Titre);
        Assert.Equal(Aichatou, verdict.Eleve);
        Assert.Equal("4e B", verdict.Classe);
        Assert.Equal("2026-2027", verdict.Annee);
    }

    [Fact]
    public void Un_QR_fabrique_sans_la_cle_est_une_carte_fausse()
    {
        var autreCle = Cle.Replace("1f", "ff");

        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(autreCle, Numero), Donnees(cartes: Carte()));

        Assert.Equal(EtatVerification.Fausse, verdict.Etat);
        Assert.Equal("Le code de contrôle ne correspond pas au numéro : cette carte n'a pas été émise par l'établissement. Retenez-la et prévenez la direction.",
            verdict.Message);
        Assert.Null(verdict.Eleve); // une fausse carte ne révèle rien de l'élève dont elle copie le numéro
    }

    [Fact]
    public void Saisie_a_la_main_numero_sans_separateurs_et_code_en_minuscules()
    {
        var code = CodeVerificationCarte.Calculer(Cle, Numero);

        var verdict = VerificationCarteScolaire.DepuisSaisie("csb-0142.26.1", $"{code[..4].ToLowerInvariant()}-{code[4..]}", Donnees(cartes: Carte()));

        Assert.Equal(EtatVerification.Valable, verdict.Etat);
    }

    /// <summary>§208 : une carte au nouveau format se retrouve avec ou sans tirets ; une ancienne carte (« · ») reste vérifiable, tapée avec des tirets.</summary>
    [Theory]
    [InlineData("CSB-0142-26-1", "CSB-0142-26-1")]
    [InlineData("CSB-0142-26-1", "csb0142261")]
    [InlineData("CSB-0142 · 26 · 1", "CSB-0142-26-1")]
    [InlineData("CSB-0142 · 26 · 1", "CSB0142 26 1")]
    public void La_saisie_retrouve_la_carte_avec_ou_sans_tirets(string numeroImprime, string saisie)
    {
        var code = CodeVerificationCarte.Calculer(Cle, numeroImprime);

        var verdict = VerificationCarteScolaire.DepuisSaisie(saisie, code, Donnees(cartes: Carte(numeroImprime)));

        Assert.Equal(EtatVerification.Valable, verdict.Etat);
    }

    [Fact]
    public void Un_code_faux_saisi_a_la_main_est_une_carte_fausse() =>
        Assert.Equal(EtatVerification.Fausse, VerificationCarteScolaire.DepuisSaisie(Numero, "ABCD-EFGH", Donnees(cartes: Carte())).Etat);

    [Fact]
    public void Une_carte_remplacee_nomme_celle_qui_la_remplace()
    {
        var remplacante = Carte("CSB-0142 · 26 · 2", rang: 2);

        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero),
            Donnees(cartes: [Carte(statut: StatutCarteScolaire.Remplacee), remplacante]));

        Assert.Equal(EtatVerification.Remplacee, verdict.Etat);
        Assert.Equal("Cette carte a été remplacée le 20 octobre 2026 par la carte n° CSB-0142 · 26 · 2. Elle ne vaut plus : retenez-la.", verdict.Message);
    }

    [Fact]
    public void Une_carte_perdue_ne_vaut_plus()
    {
        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero),
            Donnees(cartes: Carte(statut: StatutCarteScolaire.Perdue)));

        Assert.Equal(EtatVerification.Perdue, verdict.Etat);
        Assert.Equal("Cette carte a été déclarée perdue le 20 octobre 2026. Elle ne vaut plus : retenez-la.", verdict.Message);
    }

    [Fact]
    public void Une_carte_d_une_annee_passee_est_signalee()
    {
        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero), Donnees(cartes: Carte(annee: AnneePassee)));

        Assert.Equal(EtatVerification.AutreAnnee, verdict.Etat);
        Assert.Equal("Cette carte est celle de l'année 2025-2026 : elle ne vaut pas pour l'année en cours.", verdict.Message);
    }

    [Fact]
    public void Une_carte_au_code_juste_absente_du_registre_demande_de_synchroniser()
    {
        var verdict = VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero), Donnees());

        Assert.Equal(EtatVerification.Inconnue, verdict.Etat);
        Assert.Equal($"Aucune carte n° {Numero} dans le registre de ce poste. Si elle vient d'être établie sur un autre poste, synchronisez puis vérifiez de nouveau.",
            verdict.Message);
    }

    [Fact]
    public void Sans_la_cle_de_l_ecole_la_verification_est_impossible() =>
        Assert.Equal(EtatVerification.CleAbsente,
            VerificationCarteScolaire.DepuisQr(CodeVerificationCarte.ContenuQr(Cle, Numero), Donnees(cle: null, Carte())).Etat);

    [Theory]
    [InlineData("")]
    [InlineData("https://exemple.com")]
    public void Un_autre_QR_est_illisible(string saisie) =>
        Assert.Equal(EtatVerification.Illisible, VerificationCarteScolaire.DepuisQr(saisie, Donnees(cartes: Carte())).Etat);

    [Fact]
    public void Une_saisie_incomplete_dit_quoi_saisir() =>
        Assert.Equal("Saisissez le numéro de la carte (« N° … » sous la photo) et le code de contrôle (sous le QR).",
            VerificationCarteScolaire.DepuisSaisie(Numero, " ", Donnees(cartes: Carte())).Message);
}
