using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre EnseignantsNouveauViewModel après la revue "équipe pluridisciplinaire"
/// du 2026-10-04 (RAPPORT.md) : validation vivante, bornes alignées sur le
/// serveur, Email et matières enseignées réellement envoyés, "Annuler" réel,
/// message de succès personnalisé. Aucun test n'existait pour ce ViewModel
/// avant cette revue.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsNouveauViewModelTests
{
    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public List<CreerEnseignantApiRequest> Creations { get; } = [];
        public Exception? ExceptionACreer { get; set; }

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
        {
            if (ExceptionACreer is not null) throw ExceptionACreer;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private static readonly Guid IdStatut = Guid.NewGuid();

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>([new StatutEnseignantApiDto(IdStatut, "PERMANENT", "Permanent", true)]);

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static readonly Guid IdMatiereMaths = Guid.NewGuid();
    private static readonly Guid IdMatierePhysique = Guid.NewGuid();

    private sealed class FakeMatiereRepository : IMatiereRepository
    {
        public Task<IReadOnlyList<MatiereApiDto>> ObtenirMatieresAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<MatiereApiDto>>(
                [new MatiereApiDto(IdMatiereMaths, "Mathématiques", null), new MatiereApiDto(IdMatierePhysique, "Physique", null)]);

        public Task<Guid> CreerMatiereAsync(CreerMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierMatiereAsync(Guid matiereId, ModifierMatiereApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
        public Task ReactiverMatiereAsync(Guid matiereId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static EnseignantsNouveauViewModel CreerViewModel(FakeEnseignantRepository? enseignants = null) =>
        new(enseignants ?? new FakeEnseignantRepository(), new FakeStatutEnseignantRepository(), new FakeMatiereRepository());

    private static async Task<EnseignantsNouveauViewModel> CreerEtAttendreChargementAsync(FakeEnseignantRepository? enseignants = null)
    {
        var vm = CreerViewModel(enseignants);
        for (var i = 0; i < 50 && (vm.EstChargementStatuts || vm.EstChargementMatieres); i++)
            await Task.Delay(10);
        return vm;
    }

    [Fact]
    public async Task ChargementInitialPeupleStatutsEtMatieres()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();

            Assert.Single(vm.StatutsDisponibles);
            Assert.Equal(2, vm.MatieresDisponibles.Count);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task LaValidationEstVivanteDesLaFrappe()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();

            vm.Prenom = "A";
            vm.Prenom = "";
            Assert.Equal("Le prénom est obligatoire.", vm.PrenomErreur);

            vm.Prenom = "Amadou";
            Assert.Null(vm.PrenomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Theory]
    [InlineData(101, "Le prénom ne doit pas dépasser 100 caractères.")]
    public async Task PrenomRefuseAuDelaDeLaBorneServeur(int longueur, string messageAttendu)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.Prenom = new string('A', longueur);
            Assert.Equal(messageAttendu, vm.PrenomErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task TelephoneRefuseAuDelaDe30Caracteres()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.Telephone = new string('1', 31);
            Assert.Equal("Le téléphone ne doit pas dépasser 30 caractères.", vm.TelephoneErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task EmailInvalideEstSignale()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            vm.Email = "pas-un-email";
            Assert.Equal("Cette adresse email n'est pas valide.", vm.EmailErreur);

            vm.Email = "amadou@ecole.ne";
            Assert.Null(vm.EmailErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task AjouterEnvoieEmailEtLesMatieresCocheesRealement()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository();
            var vm = await CreerEtAttendreChargementAsync(enseignants);
            vm.Prenom = "Amadou";
            vm.Nom = "Ibrahim";
            vm.StatutSelectionne = vm.StatutsDisponibles[0];
            vm.Email = "amadou@ecole.ne";
            vm.MatieresDisponibles[0].EstCoche = true;

            await vm.AjouterCommand.ExecuteAsync(null);

            var requete = Assert.Single(enseignants.Creations);
            Assert.Equal("amadou@ecole.ne", requete.Email);
            Assert.NotNull(requete.MatiereIds);
            Assert.Equal([IdMatiereMaths], requete.MatiereIds);
            Assert.Equal("Amadou Ibrahim ajouté avec succès.", vm.StatutFormulaire);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task AjouterRefuseSansStatutSansAppelerLApi()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository();
            var vm = await CreerEtAttendreChargementAsync(enseignants);
            vm.Prenom = "Amadou";
            vm.Nom = "Ibrahim";

            await vm.AjouterCommand.ExecuteAsync(null);

            Assert.Equal("Le statut est obligatoire.", vm.StatutErreur);
            Assert.Empty(enseignants.Creations);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task AnnulerDemandeLaNavigationVersLaListe()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var vm = await CreerEtAttendreChargementAsync();
            string? routeDemandee = null;
            vm.NavigationDemandee += (_, route) => routeDemandee = route;

            vm.AnnulerCommand.Execute(null);

            Assert.Equal("enseignants", routeDemandee);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Ajouter_envoie_le_numero_de_carte_d_identite_et_les_annees_d_experience()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository();
            var vm = await CreerEtAttendreChargementAsync(enseignants);
            vm.Prenom = "Amadou";
            vm.Nom = "Ibrahim";
            vm.StatutSelectionne = vm.StatutsDisponibles[0];
            vm.NumeroCarteIdentite = "  NE-1234567 ";
            vm.AnneesExperience = 6;

            await vm.AjouterCommand.ExecuteAsync(null);

            var requete = Assert.Single(enseignants.Creations);
            Assert.Equal("NE-1234567", requete.NumeroCarteIdentite);
            Assert.Equal(6, requete.AnneesExperience);
            Assert.Equal(string.Empty, vm.NumeroCarteIdentite);
            Assert.Null(vm.AnneesExperience);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Sans_numero_ni_experience_les_deux_champs_partent_vides()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository();
            var vm = await CreerEtAttendreChargementAsync(enseignants);
            vm.Prenom = "Amadou";
            vm.Nom = "Ibrahim";
            vm.StatutSelectionne = vm.StatutsDisponibles[0];

            await vm.AjouterCommand.ExecuteAsync(null);

            var requete = Assert.Single(enseignants.Creations);
            Assert.Null(requete.NumeroCarteIdentite);
            Assert.Null(requete.AnneesExperience);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_numero_de_carte_d_identite_trop_long_bloque_l_enregistrement()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository();
            var vm = await CreerEtAttendreChargementAsync(enseignants);
            vm.Prenom = "Amadou";
            vm.Nom = "Ibrahim";
            vm.StatutSelectionne = vm.StatutsDisponibles[0];

            vm.NumeroCarteIdentite = new string('1', 51);
            await vm.AjouterCommand.ExecuteAsync(null);

            Assert.Equal("Le numéro de carte d'identité ne doit pas dépasser 50 caractères.", vm.NumeroCarteIdentiteErreur);
            Assert.Empty(enseignants.Creations);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
