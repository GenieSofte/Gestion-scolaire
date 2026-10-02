using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre ImporterElevesViewModel (2026-10-02, RAPPORT.md §39.17) : remplace
/// le bouton "Importer" d'ElevesListeView, jusqu'ici purement décoratif —
/// aucun test n'existait avant cette revue puisque le ViewModel n'existait
/// pas.
/// </summary>
public class ImporterElevesViewModelTests
{
    private const string EnTete = "Prenom;Nom;Matricule;DateNaissance;Sexe;LieuNaissance;EtablissementPrecedent";

    private sealed class FakeEleveRepository : IEleveRepository
    {
        public List<CreerEleveApiRequest> Creations { get; } = [];
        public Exception? EchecSurLigneContenant { get; set; }
        private string? _matriculeEnEchec;

        public void EchouerPourMatricule(string matricule, Exception exception)
        {
            _matriculeEnEchec = matricule;
            EchecSurLigneContenant = exception;
        }

        public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
        {
            if (EchecSurLigneContenant is not null && requete.NumeroMatricule == _matriculeEnEchec)
                throw EchecSurLigneContenant;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }

        public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeStatutEleveRepository : IStatutEleveRepository
    {
        public static readonly Guid IdActif = Guid.NewGuid();
        public bool AucunStatutActif { get; set; }

        public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(
                AucunStatutActif ? [] : [new StatutEleveApiDto(IdActif, "ACTIF", "Actif", true)]);

        public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    }

    private static byte[] Csv(params string[] lignesDonnees) =>
        Encoding.UTF8.GetBytes(EnTete + "\n" + string.Join("\n", lignesDonnees) + "\n");

    [Fact]
    public async Task FichierVideEstRejeteSansAucunAppelReseau()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync([]);

        Assert.Equal("Ce fichier est vide.", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task FichierSansLigneDeDonneesEstRejete()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Encoding.UTF8.GetBytes(EnTete));

        Assert.Equal("Ce fichier ne contient aucune ligne de données (seulement l'en-tête, ou rien).", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
    }

    [Fact]
    public async Task FichierTropVolumineuxEstRejeteAvantTraitement()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        var contenu = new byte[2 * 1024 * 1024 + 1];
        await vm.ImporterAsync(contenu);

        Assert.Equal("Ce fichier dépasse 2 Mo — scindez-le en plusieurs imports.", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
    }

    [Fact]
    public async Task FichierAvecTropDeLignesEstRejete()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        var lignes = Enumerable.Range(1, 2001).Select(i => $"P{i};N{i};MAT-{i};2012-03-15;;;").ToArray();
        await vm.ImporterAsync(Csv(lignes));

        Assert.Contains("plus de 2000 lignes", vm.MessageErreurFichier);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task AucunStatutActifConfigureEmpecheTouteCreation()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository { AucunStatutActif = true });

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X"));

        Assert.Equal("Aucun statut actif n'est configuré pour cet établissement — impossible d'importer.", vm.MessageErreurFichier);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task LigneValideEstReellementCreeeAvecLeStatutActif()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X"));

        Assert.True(vm.EstTermine);
        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(0, vm.NombreEchecs);
        Assert.True(vm.TousReussis);

        var requete = Assert.Single(eleves.Creations);
        Assert.Equal("Fatima", requete.Prenom);
        Assert.Equal("Souley", requete.Nom);
        Assert.Equal("MAT-01", requete.NumeroMatricule);
        Assert.Equal(new DateTime(2012, 3, 15), requete.DateNaissance);
        Assert.Equal("Féminin", requete.Sexe);
        Assert.Equal("Niamey", requete.LieuNaissance);
        Assert.Equal("École X", requete.EtablissementPrecedent);
        Assert.Equal(FakeStatutEleveRepository.IdActif, requete.StatutEleveId);

        var resultat = Assert.Single(vm.Resultats);
        Assert.True(resultat.Succes);
        Assert.Equal("Fatima Souley", resultat.NomAffiche);
    }

    [Fact]
    public async Task LigneAvecPrenomManquantEchoueSansAppelerCreerEleve()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Csv(";Souley;MAT-01;2012-03-15;;;"));

        Assert.Equal(1, vm.NombreEchecs);
        Assert.Equal(0, vm.NombreReussis);
        Assert.Empty(eleves.Creations);
        Assert.Contains("le prénom est obligatoire", Assert.Single(vm.Resultats).Message);
    }

    [Fact]
    public async Task LigneAvecDateDeNaissanceDansLeFuturEchoue()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());
        var dateFuture = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd");

        await vm.ImporterAsync(Csv($"Fatima;Souley;MAT-01;{dateFuture};;;"));

        Assert.Equal(1, vm.NombreEchecs);
        Assert.Contains("ne peut pas être dans le futur", Assert.Single(vm.Resultats).Message);
    }

    [Fact]
    public async Task UneLigneQuiEchoueCoteServeurNommeLeleveDansLeMessage()
    {
        var eleves = new FakeEleveRepository();
        eleves.EchouerPourMatricule("MAT-01", new AppelApiEchoueException("Ce numéro matricule est déjà utilisé."));
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;;;"));

        Assert.Equal(0, vm.NombreReussis);
        Assert.Equal(1, vm.NombreEchecs);
        var resultat = Assert.Single(vm.Resultats);
        Assert.Equal("Fatima Souley", resultat.NomAffiche);
        Assert.Equal("Échec : Ce numéro matricule est déjà utilisé.", resultat.Message);
    }

    [Fact]
    public async Task PlusieursLignesMelangentSuccesEtEchecsIndependamment()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Csv(
            "Fatima;Souley;MAT-01;2012-03-15;Féminin;;",
            ";NomSeul;MAT-02;2012-03-15;;;",
            "Ali;Boureima;MAT-03;2010-01-01;Masculin;;"));

        Assert.Equal(2, vm.NombreReussis);
        Assert.Equal(1, vm.NombreEchecs);
        Assert.Equal(2, eleves.Creations.Count);
        Assert.False(vm.TousReussis);
        Assert.Contains("1 échec(s)", vm.TexteResume);
    }

    [Fact]
    public async Task UnChampAvecPointVirguleEntreGuillemetsEstCorrectementDecoupe()
    {
        // Round-trip avec ElevesListeViewModel.ChamperCsv (export) : un champ
        // contenant ';' est réexporté entre guillemets — un simple
        // Split(';') romprait l'alignement des colonnes.
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());

        await vm.ImporterAsync(Csv("Fatima;\"Souley;Keita\";MAT-01;2012-03-15;;;"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Souley;Keita", eleves.Creations[0].Nom);
    }

    [Fact]
    public void ConstruireModeleCsvRenvoieLesColonnesAttendues()
    {
        var vm = new ImporterElevesViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());

        var (nomFichier, contenu) = vm.ConstruireModeleCsv();
        var texte = Encoding.UTF8.GetString(contenu);

        Assert.Equal("modele-import-eleves.csv", nomFichier);
        Assert.Contains(EnTete, texte);
    }

    [Fact]
    public void AnnulerFermeLaModaleAvecFaux()
    {
        var vm = new ImporterElevesViewModel(new FakeEleveRepository(), new FakeStatutEleveRepository());
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
    }

    [Fact]
    public async Task TerminerFermeAvecVraiSeulementSiAuMoinsUneLigneAReussi()
    {
        var eleves = new FakeEleveRepository();
        var vm = new ImporterElevesViewModel(eleves, new FakeStatutEleveRepository());
        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;;;"));

        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        vm.TerminerCommand.Execute(null);

        Assert.True(resultat);
    }
}
