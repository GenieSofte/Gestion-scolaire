using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Enseignants;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre les 4 éléments rendus réels le 2026-10-04 (audit "équipe
/// pluridisciplinaire") — recherche, tri de la colonne "Enseignant",
/// pagination, Exporter. Aucun test n'existait pour ces comportements avant
/// cette revue : ils étaient tous délibérément inertes (ou, pour la
/// recherche, liés à une propriété qui ne filtrait rien).
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnseignantsListeViewModelOperationsTests
{
    private sealed class FakeEnseignantRepository : IEnseignantRepository
    {
        public List<EnseignantApiDto> Enseignants { get; set; } = [];

        public Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<EnseignantApiDto>>(Enseignants);

        public Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEnseignantRepository : IStatutEnseignantRepository
    {
        public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>([]);

        public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static EnseignantsListeViewModel CreerViewModelConnecte(FakeEnseignantRepository enseignants) =>
        new(enseignants, new FakeStatutEnseignantRepository());

    private static EnseignantApiDto Enseignant(string prenom, string nom, string? code = null, string? specialite = null) =>
        new(Guid.NewGuid(), prenom, nom, Guid.NewGuid(), true, code, null, null, null, specialite);

    // ---------- Recherche ----------

    [Fact]
    public void LaRechercheFiltreParNomCodeOuSpecialite()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository
            {
                Enseignants =
                [
                    Enseignant("Amina", "Souley", code: "ENS-01", specialite: "Mathématiques"),
                    Enseignant("Moussa", "Garba", code: "ENS-02", specialite: "Physique"),
                ],
            };
            var vm = CreerViewModelConnecte(enseignants);
            Assert.Equal(2, vm.LignesAffichees.Count);

            vm.TermeRecherche = "Physique";
            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Moussa Garba", vm.LignesAffichees[0].Nom);

            vm.TermeRecherche = "ENS-01";
            Assert.Single(vm.LignesAffichees);
            Assert.Equal("Amina Souley", vm.LignesAffichees[0].Nom);

            vm.TermeRecherche = "introuvable";
            Assert.Empty(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Tri ----------

    [Fact]
    public void TrierParNomInverseLOrdreEtBasculeLeChevron()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository
            {
                Enseignants = [Enseignant("Zeinabou", "Z"), Enseignant("Amina", "A"), Enseignant("Moussa", "M")],
            };
            var vm = CreerViewModelConnecte(enseignants);

            Assert.False(vm.TriDescendant);
            Assert.Equal("Amina A", vm.LignesAffichees[0].Nom);
            Assert.Equal("Zeinabou Z", vm.LignesAffichees[2].Nom);

            vm.TrierParNomCommand.Execute(null);

            Assert.True(vm.TriDescendant);
            Assert.Equal("Zeinabou Z", vm.LignesAffichees[0].Nom);
            Assert.Equal("Amina A", vm.LignesAffichees[2].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Pagination ----------

    [Fact]
    public void PaginationDecoupeEnPagesDe20EtLesBoutonsReflettentLesBornes()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var liste = new List<EnseignantApiDto>();
            for (var i = 1; i <= 25; i++) liste.Add(Enseignant($"Ens{i:D2}", "X"));
            var enseignants = new FakeEnseignantRepository { Enseignants = liste };
            var vm = CreerViewModelConnecte(enseignants);

            Assert.Equal(2, vm.NombreDePages);
            Assert.Equal(1, vm.PageActuelle);
            Assert.Equal(20, vm.LignesAffichees.Count);
            Assert.Equal("Ens01 X", vm.LignesAffichees[0].Nom);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.True(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 1 à 20 sur 25 enseignant(s)", vm.TexteAffichage);

            vm.PageSuivanteCommand.Execute(null);

            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(5, vm.LignesAffichees.Count);
            Assert.Equal("Ens21 X", vm.LignesAffichees[0].Nom);
            Assert.True(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.False(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 21 à 25 sur 25 enseignant(s)", vm.TexteAffichage);

            vm.PagePrecedenteCommand.Execute(null);

            Assert.Equal(1, vm.PageActuelle);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void ChangerLaRechercheRamèneALaPage1()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var liste = new List<EnseignantApiDto>();
            for (var i = 1; i <= 25; i++) liste.Add(Enseignant($"Ens{i:D2}", "X"));
            var enseignants = new FakeEnseignantRepository { Enseignants = liste };
            var vm = CreerViewModelConnecte(enseignants);
            vm.PageSuivanteCommand.Execute(null);
            Assert.Equal(2, vm.PageActuelle);

            vm.TermeRecherche = "Ens01";

            Assert.Equal(1, vm.PageActuelle);
            Assert.Single(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Exporter ----------

    [Fact]
    public void ConstruireExportCsvNExporteQueLesLignesCocheesEtEchappeLesChampsSensibles()
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        try
        {
            var enseignants = new FakeEnseignantRepository
            {
                Enseignants = [Enseignant("Amina", "Point-virgule;Dedans"), Enseignant("Moussa", "M")],
            };
            var vm = CreerViewModelConnecte(enseignants);
            vm.Lignes[0].EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = Encoding.UTF8.GetString(contenu);

            Assert.Contains("enseignants-", nomFichier);
            Assert.Contains("Nom;Prenom;Code", texte);
            Assert.Contains("\"Point-virgule;Dedans\";Amina", texte);
            Assert.DoesNotContain("Moussa", texte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }
}
