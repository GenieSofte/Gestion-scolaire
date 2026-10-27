using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre les 5 éléments rendus réels le 2026-10-02 (RAPPORT.md §39.17,
/// équipe pluridisciplinaire) — tri de la colonne "Élève", pagination,
/// Exporter, Générer les cartes, Importer. Aucun test n'existait pour ces
/// comportements avant cette revue : ils étaient tous délibérément inertes.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class ElevesListeViewModelOperationsTests
{
    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<EleveApiDto> Eleves { get; set; } = [];
        public int NombreAppelsObtenir { get; private set; }
        public List<CreerEleveApiRequest> Creations { get; } = [];

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
        {
            NombreAppelsObtenir++;
            return Task.FromResult<IReadOnlyList<EleveApiDto>>(Eleves);
        }

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
        {
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>([new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true)]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<InscriptionApiDto>>([]);

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ElevesListeViewModel CreerViewModelConnecte(FakeEleveRepository eleves, FakeStatutEleveRepository? statuts = null)
    {
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", []);
        return new ElevesListeViewModel(eleves, statuts ?? new FakeStatutEleveRepository(), new FakeInscriptionRepository());
    }

    private static EleveApiDto Eleve(string prenom, string nom) =>
        new(Guid.NewGuid(), $"MAT-{Guid.NewGuid():N}"[..12], prenom, nom, Guid.NewGuid(), true);

    // ---------- Tri ----------

    [Fact]
    public void TrierParNomInverseLOrdreEtBasculeLeChevron()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var eleves = new FakeEleveRepository { Eleves = [Eleve("Zenabou", "Z"), Eleve("Amina", "A"), Eleve("Moussa", "M")] };
            var vm = CreerViewModelConnecte(eleves);

            Assert.False(vm.TriDescendant);
            Assert.Equal("Amina A", vm.LignesAffichees[0].Nom);
            Assert.Equal("Zenabou Z", vm.LignesAffichees[2].Nom);

            vm.TrierParNomCommand.Execute(null);

            Assert.True(vm.TriDescendant);
            Assert.Equal("Zenabou Z", vm.LignesAffichees[0].Nom);
            Assert.Equal("Amina A", vm.LignesAffichees[2].Nom);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Pagination ----------

    [Fact]
    public void PaginationDecoupeEnPagesDe20EtLesBoutonsReflettentLesBornes()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var liste = new List<EleveApiDto>();
            for (var i = 1; i <= 25; i++) liste.Add(Eleve($"Eleve{i:D2}", "X"));
            var eleves = new FakeEleveRepository { Eleves = liste };
            var vm = CreerViewModelConnecte(eleves);

            Assert.Equal(2, vm.NombreDePages);
            Assert.Equal(1, vm.PageActuelle);
            Assert.Equal(20, vm.LignesAffichees.Count);
            Assert.Equal("Eleve01 X", vm.LignesAffichees[0].Nom);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.True(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 1 à 20 sur 25 élève(s)", vm.TexteAffichage);

            vm.PageSuivanteCommand.Execute(null);

            Assert.Equal(2, vm.PageActuelle);
            Assert.Equal(5, vm.LignesAffichees.Count);
            Assert.Equal("Eleve21 X", vm.LignesAffichees[0].Nom);
            Assert.True(vm.PagePrecedenteCommand.CanExecute(null));
            Assert.False(vm.PageSuivanteCommand.CanExecute(null));
            Assert.Equal("Affichage de 21 à 25 sur 25 élève(s)", vm.TexteAffichage);

            vm.PagePrecedenteCommand.Execute(null);

            Assert.Equal(1, vm.PageActuelle);
            Assert.False(vm.PagePrecedenteCommand.CanExecute(null));
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    [Fact]
    public void ChangerLaRechercheRamèneALaPage1()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var liste = new List<EleveApiDto>();
            for (var i = 1; i <= 25; i++) liste.Add(Eleve($"Eleve{i:D2}", "X"));
            var eleves = new FakeEleveRepository { Eleves = liste };
            var vm = CreerViewModelConnecte(eleves);
            vm.PageSuivanteCommand.Execute(null);
            Assert.Equal(2, vm.PageActuelle);

            vm.TermeRecherche = "Eleve01";

            Assert.Equal(1, vm.PageActuelle);
            Assert.Single(vm.LignesAffichees);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Exporter ----------

    [Fact]
    public void ConstruireExportCsvNExporteQueLesLignesCocheesEtEchappeLesChampsSensibles()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var eleves = new FakeEleveRepository { Eleves = [Eleve("Amina", "Point-virgule;Dedans"), Eleve("Moussa", "M")] };
            var vm = CreerViewModelConnecte(eleves);
            vm.Lignes[0].EstSelectionne = true;

            var (nomFichier, contenu) = vm.ConstruireExportCsv();
            var texte = Encoding.UTF8.GetString(contenu);

            Assert.Contains("eleves-", nomFichier);
            Assert.Contains("Nom;Prenom;Matricule", texte);
            Assert.Contains("\"Point-virgule;Dedans\";Amina", texte);
            Assert.DoesNotContain("Moussa", texte);
        }
        finally { SessionUtilisateur.Fermer(); }
    }

    // ---------- Générer les cartes ----------

    [Fact]
    public void GenererCarte_ouvre_la_carte_d_un_eleve_ou_les_cartes_de_la_selection()
    {
        SessionUtilisateur.Fermer();
        ContexteDocumentEleve.Prochain = null;
        ContexteCartesClasse.Prochain = null;
        try
        {
            var eleves = new FakeEleveRepository { Eleves = [Eleve("Amina", "A"), Eleve("Moussa", "M")] };
            var vm = CreerViewModelConnecte(eleves);
            string? routeDemandee = null;
            vm.NavigationDemandee += (_, route) => routeDemandee = route;

            Assert.False(vm.GenererCarteCommand.CanExecute(null));

            vm.Lignes[0].EstSelectionne = true;
            Assert.True(vm.GenererCarteCommand.CanExecute(null));
            Assert.Equal("Générer la carte scolaire de cet élève.", vm.TexteInfoBulleCarte);
            vm.GenererCarteCommand.Execute(null);
            Assert.Equal("eleves-carte-scolaire", routeDemandee);
            Assert.Same(vm.Lignes[0], ContexteDocumentEleve.Prochain);

            vm.Lignes[1].EstSelectionne = true;
            Assert.True(vm.GenererCarteCommand.CanExecute(null));
            Assert.Equal("Générer les cartes scolaires des 2 élèves sélectionnés, en un fichier.", vm.TexteInfoBulleCarte);
            vm.GenererCarteCommand.Execute(null);
            Assert.Equal("eleves-cartes-classe", routeDemandee);
            Assert.Equal([vm.Lignes[0].Id, vm.Lignes[1].Id], ContexteCartesClasse.Prochain!.Eleves);
        }
        finally
        {
            ContexteDocumentEleve.Prochain = null;
            ContexteCartesClasse.Prochain = null;
            SessionUtilisateur.Fermer();
        }
    }

    // ---------- Importer ----------

    [Fact]
    public async Task ImporterOuvreLaModaleEtRechargeLaListeApresUnImportReussi()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var eleves = new FakeEleveRepository { Eleves = [Eleve("Amina", "A")] };
            var vm = CreerViewModelConnecte(eleves);
            Assert.Equal(1, eleves.NombreAppelsObtenir);
            Assert.Null(ServiceModal.Instance.ModalActif);

            var tacheImport = vm.ImporterCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ImporterElevesViewModel>(ServiceModal.Instance.ModalActif);

            var csv = "Prenom;Nom;Matricule;DateNaissance;Sexe;LieuNaissance;EtablissementPrecedent\n"
                + "Fatima;Souley;MAT-999;2012-03-15;Féminin;Niamey;École X\n";
            await modal.ImporterAsync(Encoding.UTF8.GetBytes(csv));

            Assert.Equal(1, modal.NombreReussis);
            Assert.Single(eleves.Creations);

            modal.TerminerCommand.Execute(null);
            await tacheImport;

            Assert.Null(ServiceModal.Instance.ModalActif);
            Assert.Equal(2, eleves.NombreAppelsObtenir);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ImporterElevesViewModel modalRestant) modalRestant.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }

    [Fact]
    public async Task ImporterNeRechargePasSiAucuneLigneNAEteImportee()
    {
        SessionUtilisateur.Fermer();
        try
        {
            var eleves = new FakeEleveRepository { Eleves = [] };
            var vm = CreerViewModelConnecte(eleves);

            var tacheImport = vm.ImporterCommand.ExecuteAsync(null);
            var modal = Assert.IsType<ImporterElevesViewModel>(ServiceModal.Instance.ModalActif);

            var csv = "Prenom;Nom;Matricule;DateNaissance;Sexe;LieuNaissance;EtablissementPrecedent\n"
                + ";Souley;MAT-999;2012-03-15;Féminin;Niamey;École X\n"; // prénom manquant -> échec
            await modal.ImporterAsync(Encoding.UTF8.GetBytes(csv));

            Assert.Equal(0, modal.NombreReussis);
            Assert.Equal(1, modal.NombreEchecs);
            Assert.Empty(eleves.Creations);

            var nombreAppelsAvantFermeture = eleves.NombreAppelsObtenir;
            modal.TerminerCommand.Execute(null);
            await tacheImport;

            Assert.Equal(nombreAppelsAvantFermeture, eleves.NombreAppelsObtenir);
        }
        finally
        {
            if (ServiceModal.Instance.ModalActif is ImporterElevesViewModel modalRestant) modalRestant.AnnulerCommand.Execute(null);
            SessionUtilisateur.Fermer();
        }
    }
}
