using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Volet de consultation de la liste (RAPPORT.md §106) : il montrait seulement nom, matricule et statut — ce que la ligne du tableau disait déjà. Il lit désormais, pour la SEULE ligne
/// consultée, la classe, l'âge, le tuteur principal et la situation financière ; chaque fait est lu indépendamment des autres.</summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelApercuVoletTests
{
    private sealed class FauxEleves(params EleveApiDto[] eleves) : IEleveRepository
    {
        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveApiDto>>(eleves);
        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FauxInscriptions : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);
        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ElevesListeViewModel Creer(FauxServiceFicheEleve service, params string[] permissions)
    {
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions);
        var eleve = new EleveApiDto(Guid.NewGuid(), "NE-0042", "Awa", "Kader", Guid.NewGuid(), true, "Féminin", new DateTime(2012, 4, 9));
        return new ElevesListeViewModel(new FauxEleves(eleve), new FauxStatutEleveRepositoryFiche(), new FauxInscriptions(), service);
    }

    [Fact]
    public async Task Le_volet_lit_classe_age_tuteur_principal_et_situation_financiere()
    {
        try
        {
            var service = new FauxServiceFicheEleve
            {
                Scolarite = new ScolariteEleve(Guid.NewGuid(), "3ème A", "2026-2027", null, []),
                Tuteurs = [FicheEleveFabrique.Tuteur()],
                Finances = new FinancesEleve([FicheEleveFabrique.Echeancier("Scolarité", 150000m, 0m, DateTime.Today.AddDays(-40))], []),
            };
            var vm = Creer(service);
            await Task.Delay(50);
            vm.LigneConsultee = vm.Lignes.Single();
            await vm.ChargementApercu;

            Assert.True(vm.Apercu.ADonnees);
            var apercu = vm.Apercu.Donnees!;
            Assert.Equal("3ème A", apercu.Classe);
            Assert.Equal("Fatima Souleymane", apercu.Tuteur);
            Assert.Equal("+227 90 12 34 56", apercu.TuteurTelephone);
            Assert.True(apercu.ATelephone);
            Assert.Equal("Impayé", apercu.StatutFinancier);
            Assert.True(apercu.FinancesImpaye);
            Assert.False(apercu.FinancesNeutres);
            Assert.EndsWith("ans", apercu.Age);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_fait_illisible_n_empeche_pas_d_afficher_les_autres()
    {
        try
        {
            var service = new FauxServiceFicheEleve { Scolarite = new ScolariteEleve(Guid.NewGuid(), "3ème A", "2026-2027", null, []) };
            service.Pannes.Add("Finances");
            service.Pannes.Add("Tuteurs");
            var vm = Creer(service);
            await Task.Delay(50);
            vm.LigneConsultee = vm.Lignes.Single();
            await vm.ChargementApercu;

            Assert.True(vm.Apercu.ADonnees);
            Assert.Equal("3ème A", vm.Apercu.Donnees!.Classe);
            Assert.Equal("—", vm.Apercu.Donnees.Tuteur);
            Assert.Equal("—", vm.Apercu.Donnees.StatutFinancier);
            Assert.True(vm.Apercu.Donnees.FinancesNeutres);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Si_rien_n_est_lisible_le_volet_le_dit_avec_reessayer_sans_detail_technique()
    {
        try
        {
            var service = new FauxServiceFicheEleve();
            service.Pannes.Add("Scolarite");
            service.Pannes.Add("Finances");
            service.Pannes.Add("Tuteurs");
            var vm = Creer(service);
            await Task.Delay(50);
            vm.LigneConsultee = vm.Lignes.Single();
            await vm.ChargementApercu;

            Assert.True(vm.Apercu.AErreur);
            Assert.Equal("Les informations de cet élève n'ont pas pu être chargées.", vm.Apercu.MessageErreur);
            Assert.DoesNotContain("Panne", vm.Apercu.MessageErreur);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Un_eleve_sans_tuteur_ni_frais_ni_classe_est_dit_tel_quel_sans_valeur_inventee()
    {
        try
        {
            var vm = Creer(new FauxServiceFicheEleve());
            await Task.Delay(50);
            vm.LigneConsultee = vm.Lignes.Single();
            await vm.ChargementApercu;

            var apercu = vm.Apercu.Donnees!;
            Assert.Equal("Aucune inscription", apercu.Classe);
            Assert.Equal("Aucun tuteur enregistré", apercu.Tuteur);
            Assert.False(apercu.ATelephone);
            Assert.Equal("Aucun frais", apercu.StatutFinancier);
            Assert.True(apercu.FinancesNeutres);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Archiver_et_Reactiver_ne_sont_proposes_qu_a_qui_detient_le_droit()
    {
        try
        {
            var sansDroit = Creer(new FauxServiceFicheEleve());
            Assert.False(sansDroit.PeutChangerStatut);

            var avecDroit = Creer(new FauxServiceFicheEleve(), CodesPermission.EleveChangerStatut);
            Assert.True(avecDroit.PeutChangerStatut);
            await Task.CompletedTask;
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Sans_le_droit_Archiver_donne_un_message_clair_au_lieu_de_masquer_la_liste()
    {
        try
        {
            var vm = Creer(new FauxServiceFicheEleve());
            await Task.Delay(50);

            await vm.ArchiverCommand.ExecuteAsync(vm.Lignes.Single());

            Assert.Equal("Vous n'avez pas le droit d'archiver un élève. Demandez à un administrateur de le faire.", vm.MessageEchec);
            Assert.True(vm.EstPret);
            Assert.Null(vm.ErreurChargement);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public async Task Les_messages_se_ferment()
    {
        try
        {
            var vm = Creer(new FauxServiceFicheEleve());
            await Task.Delay(50);
            await vm.ArchiverCommand.ExecuteAsync(vm.Lignes.Single());
            Assert.True(vm.AUnEchec);

            vm.FermerMessagesCommand.Execute(null);

            Assert.False(vm.AUnEchec);
            Assert.False(vm.AConfirmation);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
