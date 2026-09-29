using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.JournalAudit;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Couvre le rebranchement du 2026-09-21 (recommandation UX/UI
/// validée) : JournalAuditViewModel charge désormais GET /api/journal-audit
/// au lieu de 9 entrées codées en dur.</summary>
[Collection("État applicatif statique séquentiel")]
public class JournalAuditViewModelTests
{
    private sealed class FakeJournalAuditRepository : IJournalAuditRepository
    {
        public IReadOnlyList<JournalAuditEntreeApiDto> Entrees { get; set; } = [];
        public Exception? Echec { get; set; }

        public Task<IReadOnlyList<JournalAuditEntreeApiDto>> ObtenirJournalAuditAsync(CancellationToken ct)
        {
            if (Echec is not null) throw Echec;
            return Task.FromResult(Entrees);
        }
    }

    private static async Task AttendreChargementAsync(JournalAuditViewModel vm)
    {
        for (var i = 0; i < 100 && vm.EstChargement; i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Constructeur_charge_les_entrees_reelles()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalAuditRepository
            {
                Entrees =
                [
                    new JournalAuditEntreeApiDto(Guid.NewGuid(), DateTime.UtcNow, "Aminata Souleymane", "modification", "notes", "Note"),
                ],
            };
            var vm = new JournalAuditViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Null(vm.ErreurChargement);
            Assert.Single(vm.Entrees);
            Assert.Equal("Aminata Souleymane", vm.Entrees[0].Nom);
            Assert.Equal("AS", vm.Entrees[0].Initiales);
            Assert.Equal("modification", vm.Entrees[0].Action);
            Assert.Contains("Aujourd'hui", vm.Entrees[0].Horodatage);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_affiche_lerreur_du_serveur()
    {
        SessionUtilisateur.Fermer();
        try
        {
            SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
            var service = new FakeJournalAuditRepository { Echec = new AppelApiEchoueException("Session expirée.") };
            var vm = new JournalAuditViewModel(service);
            await AttendreChargementAsync(vm);

            Assert.Equal("Session expirée.", vm.ErreurChargement);
            Assert.Empty(vm.Entrees);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task Constructeur_refuse_sans_session_ouverte()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var vm = new JournalAuditViewModel(new FakeJournalAuditRepository());
            await AttendreChargementAsync(vm);

            Assert.Equal("Vous devez être connecté pour consulter le journal d'audit.", vm.ErreurChargement);
        }
        finally
        {
            SessionUtilisateur.Fermer();
        }
    }
}
