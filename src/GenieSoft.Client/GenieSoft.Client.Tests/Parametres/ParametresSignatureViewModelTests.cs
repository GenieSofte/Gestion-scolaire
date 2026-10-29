using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Paramètres › Identité, « Signature et cachet » (RAPPORT.md §127.5, lot 4) : l'aperçu sur une carte d'exemple AVANT d'enregistrer, le mot de
/// passe redemandé à chaque dépôt, remplacement ou retrait, le choix numérique ou zone vide, le droit de la direction, et un message de succès et
/// d'échec par action.</summary>
[Collection("État applicatif statique séquentiel")]
public class ParametresSignatureViewModelTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private sealed class FauxVisuels : IServiceVisuelsOfficiels
    {
        public List<VisuelOfficielLigne> Visuels { get; } = [];
        public bool? Numerique { get; private set; }
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<VisuelOfficielLigne>> ObtenirAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<VisuelOfficielLigne>>(Visuels.ToList());

        public Task DeposerAsync(TypeVisuelOfficiel type, byte[] png, CancellationToken ct)
        {
            if (Echec is { } e) return Task.FromException(e);
            Visuels.RemoveAll(v => v.Type == type);
            Visuels.Add(new VisuelOfficielLigne(type, png, new DateTime(2026, 10, 26, 9, 0, 0, DateTimeKind.Utc), "Moussa Garba"));
            return Task.CompletedTask;
        }

        public Task RetirerAsync(TypeVisuelOfficiel type, CancellationToken ct)
        {
            Visuels.RemoveAll(v => v.Type == type);
            return Task.CompletedTask;
        }

        public Task ChoisirSignatureNumeriqueAsync(bool numerique, CancellationToken ct)
        {
            Numerique = numerique;
            return Task.CompletedTask;
        }
    }

    private sealed class FausseReverification(StatutReverification statut, int essais = 3) : IServiceReverificationMotDePasse
    {
        public int Appels { get; private set; }

        public Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct)
        {
            Appels++;
            return Task.FromResult(new ResultatReverification(statut, essais));
        }
    }

    private static async Task<(ParametresSignatureViewModel Vm, FauxVisuels Visuels, FausseReverification Reverification)> OuvrirAsync(
        StatutReverification statut = StatutReverification.Valide, bool numerique = false, Action<FauxVisuels>? preparer = null)
    {
        var visuels = new FauxVisuels();
        preparer?.Invoke(visuels);
        var etablissement = new FauxEtablissement
        {
            Etablissement = Tests.ConstructeurCarteScolaireTests.Babari() with { SignatureNumeriqueCarte = numerique },
        };
        var reverification = new FausseReverification(statut);
        var vm = new ParametresSignatureViewModel(etablissement, visuels, reverification);
        for (var i = 0; i < 50 && vm.EstChargement; i++) await Task.Delay(10);
        return (vm, visuels, reverification);
    }

    private static async Task AvecSessionAsync(Func<Task> test, params string[] permissions)
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test",
                permissions.Length == 0 ? [CodesPermission.EtablissementSignatureGerer, CodesPermission.EtablissementConsulter] : permissions);
            await test();
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public Task Sans_image_les_zones_sont_vides_et_le_choix_est_la_zone_manuelle() => AvecSessionAsync(async () =>
    {
        var (vm, _, _) = await OuvrirAsync();

        Assert.True(vm.PeutGerer);
        Assert.False(vm.SignatureNumerique);
        Assert.False(vm.ASignature);
        Assert.False(vm.ACachet);
        Assert.Equal("Aucune signature enregistrée.", vm.EtatSignature);
        Assert.Equal("Aucun cachet enregistré.", vm.EtatCachet);
        Assert.NotNull(vm.ApercuCarte);
        Assert.Null(vm.ApercuCarte!.Signature);
    });

    [Fact]
    public Task Choisir_une_image_montre_l_apercu_avant_d_enregistrer_puis_le_mot_de_passe_l_enregistre() => AvecSessionAsync(async () =>
    {
        var (vm, visuels, reverification) = await OuvrirAsync(numerique: true);

        vm.PreparerDepot(TypeVisuelOfficiel.Signature, Png);

        Assert.True(vm.EstConfirmationOuverte);
        Assert.Equal("Enregistrer la signature", vm.TitreConfirmation);
        Assert.Equal("data:image/png;base64," + Convert.ToBase64String(Png), vm.ApercuCarte!.Signature); // aperçu avec l'image en attente
        Assert.Empty(visuels.Visuels); // rien n'est encore enregistré
        Assert.False(vm.ConfirmerCommand.CanExecute(null)); // mot de passe requis

        vm.MotDePasse = "secret";
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal(1, reverification.Appels);
        Assert.Single(visuels.Visuels);
        Assert.False(vm.EstConfirmationOuverte);
        Assert.Equal(string.Empty, vm.MotDePasse);
        Assert.Equal("La signature est enregistrée : elle figurera sur les prochaines cartes. "
                     + "Enregistré sur ce poste : envoyé au serveur à la prochaine synchronisation.", vm.MessageConfirmation);
        Assert.True(vm.ASignature);
        Assert.StartsWith("Déposée le 26 octobre 2026 par Moussa Garba", vm.EtatSignature);
    }, CodesPermission.EtablissementSignatureGerer);

    [Fact]
    public Task Avant_et_apres_sont_montres_pendant_la_confirmation_puis_effaces() => AvecSessionAsync(async () =>
    {
        // RAPPORT.md §149 : « Avant » (l'image choisie) n'est que montré, jamais enregistré ; tout disparaît à l'annulation.
        var (vm, visuels, _) = await OuvrirAsync(numerique: true);
        var avant = new byte[] { 1, 2, 3 };

        vm.PreparerDepot(TypeVisuelOfficiel.Signature, Png, avant);

        Assert.True(vm.AfficherAvantApres);
        Assert.Equal("data:image/png;base64," + Convert.ToBase64String(avant), vm.ApercuAvant);
        Assert.Equal("data:image/png;base64," + Convert.ToBase64String(Png), vm.ApercuApres);

        vm.AnnulerConfirmationCommand.Execute(null);

        Assert.False(vm.AfficherAvantApres);
        Assert.Null(vm.ApercuAvant);
        Assert.Empty(visuels.Visuels);
    }, CodesPermission.EtablissementSignatureGerer);

    [Fact]
    public Task Avec_la_zone_vide_choisie_le_message_le_rappelle() => AvecSessionAsync(async () =>
    {
        var (vm, _, _) = await OuvrirAsync();
        vm.PreparerDepot(TypeVisuelOfficiel.Cachet, Png);
        vm.MotDePasse = "secret";

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.StartsWith("Le cachet est enregistré. Les cartes gardent la zone vide tant que « Signature et cachet numériques » n'est pas choisi.",
            vm.MessageConfirmation);
    });

    [Fact]
    public Task Un_mot_de_passe_incorrect_n_enregistre_rien() => AvecSessionAsync(async () =>
    {
        var (vm, visuels, _) = await OuvrirAsync(StatutReverification.MotDePasseIncorrect);
        vm.PreparerDepot(TypeVisuelOfficiel.Signature, Png);
        vm.MotDePasse = "faux";

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Empty(visuels.Visuels);
        Assert.True(vm.EstConfirmationOuverte);
        Assert.Equal("Mot de passe incorrect. Il vous reste 3 essais.", vm.MessageMotDePasse);
        Assert.Equal(string.Empty, vm.MotDePasse);
    });

    [Fact]
    public Task Un_compte_verrouille_ou_une_verification_impossible_ont_leur_message() => AvecSessionAsync(async () =>
    {
        var (verrouille, _, _) = await OuvrirAsync(StatutReverification.CompteVerrouille);
        verrouille.PreparerDepot(TypeVisuelOfficiel.Signature, Png);
        verrouille.MotDePasse = "x";
        await verrouille.ConfirmerCommand.ExecuteAsync(null);

        var (indisponible, _, _) = await OuvrirAsync(StatutReverification.Indisponible);
        indisponible.PreparerDepot(TypeVisuelOfficiel.Signature, Png);
        indisponible.MotDePasse = "x";
        await indisponible.ConfirmerCommand.ExecuteAsync(null);

        Assert.StartsWith("Trop d'essais. Par sécurité, votre compte est verrouillé", verrouille.MessageMotDePasse);
        Assert.StartsWith("Impossible de vérifier votre mot de passe sur ce poste", indisponible.MessageMotDePasse);
    });

    [Fact]
    public Task Un_echec_d_enregistrement_donne_un_message_clair_jamais_technique() => AvecSessionAsync(async () =>
    {
        var (vm, visuels, _) = await OuvrirAsync();
        visuels.Echec = new DomainException("L'image de la signature doit mesurer au plus 600 pixels de côté.");
        vm.PreparerDepot(TypeVisuelOfficiel.Signature, Png);
        vm.MotDePasse = "secret";

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("La signature n'a pas pu être enregistrée. L'image de la signature doit mesurer au plus 600 pixels de côté.", vm.MessageErreur);
        Assert.Null(vm.MessageConfirmation);
    });

    [Fact]
    public Task Un_fichier_refuse_au_traitement_affiche_sa_raison() => AvecSessionAsync(async () =>
    {
        var (vm, _, _) = await OuvrirAsync();

        vm.RejeterFichier("Ce fichier n'est pas une image PNG ou JPEG : photographiez ou scannez le cachet, puis choisissez l'image obtenue.");

        Assert.Equal("Ce fichier n'est pas une image PNG ou JPEG : photographiez ou scannez le cachet, puis choisissez l'image obtenue.", vm.MessageErreur);
        Assert.False(vm.EstConfirmationOuverte);
    });

    [Fact]
    public Task Retirer_demande_aussi_le_mot_de_passe() => AvecSessionAsync(async () =>
    {
        var (vm, visuels, reverification) = await OuvrirAsync(preparer: v => v.Visuels.Add(
            new VisuelOfficielLigne(TypeVisuelOfficiel.Cachet, Png, DateTime.UtcNow, "Moussa Garba")));

        vm.DemanderRetraitCommand.Execute(TypeVisuelOfficiel.Cachet);
        Assert.Equal("Retirer le cachet", vm.TitreConfirmation);
        vm.MotDePasse = "secret";
        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal(1, reverification.Appels);
        Assert.Empty(visuels.Visuels);
        Assert.StartsWith("Le cachet est retiré : les prochaines cartes auront la zone vide, à tamponner à la main.", vm.MessageConfirmation);
        Assert.False(vm.ACachet);
    });

    [Fact]
    public Task Choisir_la_signature_numerique_s_enregistre_aussitot() => AvecSessionAsync(async () =>
    {
        var (vm, visuels, _) = await OuvrirAsync();

        await vm.ChoisirNumeriqueCommand.ExecuteAsync(true);

        Assert.True(visuels.Numerique);
        Assert.True(vm.SignatureNumerique);
        Assert.StartsWith("Les cartes porteront la signature et le cachet numériques.", vm.MessageConfirmation);

        await vm.ChoisirNumeriqueCommand.ExecuteAsync(false);
        Assert.False(visuels.Numerique);
        Assert.StartsWith("Les cartes auront la zone vide, à signer et tamponner à la main.", vm.MessageConfirmation);
    });

    [Fact]
    public Task Sans_le_droit_de_la_direction_rien_ne_se_modifie() => AvecSessionAsync(async () =>
    {
        var (vm, _, _) = await OuvrirAsync();

        Assert.False(vm.PeutGerer);
        Assert.Equal("Seule la direction peut déposer, remplacer ou retirer la signature et le cachet.", vm.TexteDroit);
        vm.PreparerDepot(TypeVisuelOfficiel.Signature, Png);
        Assert.False(vm.EstConfirmationOuverte);
    }, CodesPermission.EtablissementConsulter, CodesPermission.EtablissementModifier);
}
