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
    private const string EnTete = "Prenom;Nom;Matricule;DateNaissance;Sexe;LieuNaissance;EtablissementPrecedent;Classe";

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

    private sealed class FakeClasseRepository : IClasseRepository
    {
        public List<ClasseApiDto> Items { get; set; } = [];
        public Task<IReadOnlyList<ClasseApiDto>> ObtenirClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ClasseApiDto>>(Items);
        public Task<Guid> CreerClasseAsync(CreerClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierClasseAsync(Guid classeId, ModifierClasseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
        public Task ReactiverClasseAsync(Guid classeId, CancellationToken ct) => throw new NotSupportedException("Non utilisé par ce test.");
    }

    private sealed class FakeInscriptionRepository : IInscriptionRepository
    {
        public List<CreerInscriptionApiRequest> Creations { get; } = [];
        public Exception? ExceptionACreer { get; set; }

        public Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct) => throw new NotSupportedException();

        public Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
        {
            if (ExceptionACreer is not null) throw ExceptionACreer;
            Creations.Add(requete);
            return Task.FromResult(Guid.NewGuid());
        }
    }

    private sealed class FakeAnneeScolaireRepository : IAnneeScolaireRepository
    {
        public List<AnneeScolaireApiDto> Items { get; set; } = [];
        public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Items);
        public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct) => throw new NotSupportedException();
    }

    private static ImporterElevesViewModel CreerVm(
        IEleveRepository? eleves = null, IStatutEleveRepository? statuts = null,
        IClasseRepository? classes = null, IInscriptionRepository? inscriptions = null, IAnneeScolaireRepository? annees = null)
        => new(
            eleves ?? new FakeEleveRepository(), statuts ?? new FakeStatutEleveRepository(),
            classes ?? new FakeClasseRepository(), inscriptions ?? new FakeInscriptionRepository(), annees ?? new FakeAnneeScolaireRepository());

    private static byte[] Csv(params string[] lignesDonnees) =>
        Encoding.UTF8.GetBytes(EnTete + "\n" + string.Join("\n", lignesDonnees) + "\n");

    [Fact]
    public async Task FichierVideEstRejeteSansAucunAppelReseau()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync([]);

        Assert.Equal("Ce fichier est vide.", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task FichierSansLigneDeDonneesEstRejete()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Encoding.UTF8.GetBytes(EnTete));

        Assert.Equal("Ce fichier ne contient aucune ligne de données (seulement l'en-tête, ou rien).", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
    }

    [Fact]
    public async Task FichierTropVolumineuxEstRejeteAvantTraitement()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        var contenu = new byte[2 * 1024 * 1024 + 1];
        await vm.ImporterAsync(contenu);

        Assert.Equal("Ce fichier dépasse 2 Mo — scindez-le en plusieurs imports.", vm.MessageErreurFichier);
        Assert.False(vm.EstTermine);
    }

    [Fact]
    public async Task FichierAvecTropDeLignesEstRejete()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        var lignes = Enumerable.Range(1, 2001).Select(i => $"P{i};N{i};MAT-{i};2012-03-15;;;").ToArray();
        await vm.ImporterAsync(Csv(lignes));

        Assert.Contains("plus de 2000 lignes", vm.MessageErreurFichier);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task AucunStatutActifConfigureEmpecheTouteCreation()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves, new FakeStatutEleveRepository { AucunStatutActif = true });

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X"));

        Assert.Equal("Aucun statut actif n'est configuré pour cet établissement — impossible d'importer.", vm.MessageErreurFichier);
        Assert.Empty(eleves.Creations);
    }

    [Fact]
    public async Task LigneValideEstReellementCreeeAvecLeStatutActif()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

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
        var vm = CreerVm(eleves);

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
        var vm = CreerVm(eleves);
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
        var vm = CreerVm(eleves);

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
        var vm = CreerVm(eleves);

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
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Csv("Fatima;\"Souley;Keita\";MAT-01;2012-03-15;;;"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Souley;Keita", eleves.Creations[0].Nom);
    }

    [Fact]
    public async Task UneColonneClasseRenseigneeCreeReellementLInscription()
    {
        var classeId = Guid.NewGuid();
        var anneeId = Guid.NewGuid();
        var eleves = new FakeEleveRepository();
        var inscriptions = new FakeInscriptionRepository();
        var classes = new FakeClasseRepository { Items = [new(classeId, "6e A", Guid.NewGuid(), null, anneeId, 40, CycleApi.College, TypeEnseignementApi.General, null)] };
        var vm = CreerVm(eleves, classes: classes, inscriptions: inscriptions);

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X;6e A"));

        Assert.Equal(1, vm.NombreReussis);
        var inscription = Assert.Single(inscriptions.Creations);
        Assert.Equal(classeId, inscription.ClasseId);
        Assert.Equal(anneeId, inscription.AnneeScolaireId);
        Assert.Equal("Importé avec succès, affecté à la classe « 6e A ».", Assert.Single(vm.Resultats).Message);
    }

    [Fact]
    public async Task UneColonneClasseAvecUnNomInconnuEstUnAvertissementPasUnEchec()
    {
        var eleves = new FakeEleveRepository();
        var inscriptions = new FakeInscriptionRepository();
        var vm = CreerVm(eleves, inscriptions: inscriptions);

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X;Classe Fantôme"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(0, vm.NombreEchecs);
        Assert.Single(eleves.Creations);
        Assert.Empty(inscriptions.Creations);
        Assert.Contains("aucune classe nommée « Classe Fantôme » n'existe", Assert.Single(vm.Resultats).Message);
    }

    [Fact]
    public async Task DeuxClassesPortantLeMemeNomResolventVersLAnneeLaPlusRecente()
    {
        // Même garde-fou que StageViewModel.ChargerAsync (RAPPORT.md §48) :
        // une classe reconduite chaque année scolaire ne doit jamais être
        // choisie arbitrairement.
        var classeAnneeDerniereId = Guid.NewGuid();
        var classeAnneeCouranteId = Guid.NewGuid();
        var anneeDerniereId = Guid.NewGuid();
        var anneeCouranteId = Guid.NewGuid();
        var eleves = new FakeEleveRepository();
        var inscriptions = new FakeInscriptionRepository();
        var classes = new FakeClasseRepository
        {
            Items =
            [
                new(classeAnneeDerniereId, "6e A", Guid.NewGuid(), null, anneeDerniereId, 40, CycleApi.College, TypeEnseignementApi.General, null),
                new(classeAnneeCouranteId, "6e A", Guid.NewGuid(), null, anneeCouranteId, 40, CycleApi.College, TypeEnseignementApi.General, null),
            ],
        };
        var annees = new FakeAnneeScolaireRepository
        {
            Items =
            [
                new(anneeDerniereId, "2024-2025", DateTime.Today.AddYears(-1).AddMonths(-3), DateTime.Today.AddYears(-1).AddMonths(6)),
                new(anneeCouranteId, "2025-2026", DateTime.Today.AddMonths(-3), DateTime.Today.AddMonths(6)),
            ],
        };
        var vm = CreerVm(eleves, classes: classes, inscriptions: inscriptions, annees: annees);

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X;6e A"));

        Assert.Equal(classeAnneeCouranteId, Assert.Single(inscriptions.Creations).ClasseId);
    }

    [Fact]
    public async Task UnEchecDAffectationDeClasseResteUnAvertissementPasUnEchecDeLigne()
    {
        var classeId = Guid.NewGuid();
        var eleves = new FakeEleveRepository();
        var inscriptions = new FakeInscriptionRepository { ExceptionACreer = new AppelApiEchoueException("Cet élève a déjà une inscription pour cette année scolaire.") };
        var classes = new FakeClasseRepository { Items = [new(classeId, "6e A", Guid.NewGuid(), null, Guid.NewGuid(), 40, CycleApi.College, TypeEnseignementApi.General, null)] };
        var vm = CreerVm(eleves, classes: classes, inscriptions: inscriptions);

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;Féminin;Niamey;École X;6e A"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(0, vm.NombreEchecs);
        Assert.Contains("l'affectation à la classe a échoué", Assert.Single(vm.Resultats).Message);
    }

    [Fact]
    public void ConstruireModeleCsvRenvoieLesColonnesAttendues()
    {
        var vm = CreerVm();

        var (nomFichier, contenu) = vm.ConstruireModeleCsv();
        var texte = Encoding.UTF8.GetString(contenu);

        Assert.Equal("modele-import-eleves.csv", nomFichier);
        Assert.Contains(EnTete, texte);
    }

    [Fact]
    public void AnnulerFermeLaModaleAvecFaux()
    {
        var vm = CreerVm();
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);

        vm.AnnulerCommand.Execute(null);

        Assert.False(resultat);
    }

    [Fact]
    public async Task UnFichierSepareParDesVirgulesEstImporteCorrectement()
    {
        // 2026-10-19, constat réel : les fichiers exportés depuis Excel ne
        // sont pas tous en ';' — un ',' doit être détecté et utilisé.
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);
        var contenu = Encoding.UTF8.GetBytes(
            "Prenom,Nom,Matricule,DateNaissance,Sexe,LieuNaissance,EtablissementPrecedent,Classe\n" +
            "Fatima,Souley,MAT-01,2012-03-15,Féminin,Niamey,École X\n");

        await vm.ImporterAsync(contenu);

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Fatima", eleves.Creations[0].Prenom);
        Assert.Equal("Souley", eleves.Creations[0].Nom);
        Assert.Equal("Niamey", eleves.Creations[0].LieuNaissance);
    }

    [Fact]
    public async Task UnFichierSepareParDesTabulationsEstImporteCorrectement()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);
        var contenu = Encoding.UTF8.GetBytes(
            "Prenom\tNom\tMatricule\tDateNaissance\tSexe\tLieuNaissance\tEtablissementPrecedent\tClasse\n" +
            "Fatima\tSouley\tMAT-01\t2012-03-15\tFéminin\tNiamey\tÉcole X\n");

        await vm.ImporterAsync(contenu);

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Souley", eleves.Creations[0].Nom);
    }

    [Fact]
    public async Task UnFichierSansEnTeteImporteQuandMemeSaPremiereLigneDeDonnees()
    {
        // 2026-10-19, constat réel : un Skip(1) systématique perdait
        // silencieusement la 1re élève d'un fichier sans en-tête.
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Encoding.UTF8.GetBytes(
            "Fatima;Souley;MAT-01;2012-03-15;Féminin;;\n" +
            "Ali;Boureima;MAT-02;2010-01-01;Masculin;;\n"));

        Assert.Equal(2, vm.NombreReussis);
        Assert.Equal(0, vm.NombreEchecs);
        Assert.Equal("Fatima", eleves.Creations[0].Prenom);
        Assert.Equal("Ali", eleves.Creations[1].Prenom);
    }

    [Theory]
    [InlineData("15/03/2012")]
    [InlineData("15-03-2012")]
    [InlineData("2012-03-15")]
    public async Task UneDateDeNaissanceJourPremierDansPlusieursFormatsEstAcceptee(string dateTexte)
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Csv($"Fatima;Souley;MAT-01;{dateTexte};;;"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(new DateTime(2012, 3, 15), eleves.Creations[0].DateNaissance);
    }

    [Fact]
    public async Task UneDateAuFormatMoisPremierEstAcceptEeSeulementSiJourPremierEstImpossible()
    {
        // "03/25/2012" : 25 n'est pas un mois valide donc JJ/MM échoue —
        // repli sur MM/JJ/AAAA (25 mars 2012), jamais l'inverse en cas
        // d'ambiguïté réelle.
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;03/25/2012;;;"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(new DateTime(2012, 3, 25), eleves.Creations[0].DateNaissance);
    }

    [Theory]
    [InlineData("M", "Masculin")]
    [InlineData("H", "Masculin")]
    [InlineData("homme", "Masculin")]
    [InlineData("Garçon", "Masculin")]
    [InlineData("masculin", "Masculin")]
    [InlineData("F", "Féminin")]
    [InlineData("femme", "Féminin")]
    [InlineData("Fille", "Féminin")]
    [InlineData("féminin", "Féminin")]
    public async Task LeSexeEstNormaliseDepuisPlusieursAbreviations(string valeurFichier, string attendu)
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);

        await vm.ImporterAsync(Csv($"Fatima;Souley;MAT-01;2012-03-15;{valeurFichier};;"));

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal(attendu, eleves.Creations[0].Sexe);
    }

    [Fact]
    public async Task UnFichierEncodeEnWindows1252EstDecodeSansCorrompreLesAccents()
    {
        // 2026-10-19, constat réel : des fichiers exportés en CSV "ANSI"
        // depuis Excel ne sont pas en UTF-8 — un GetString forcé en UTF-8
        // ne lève pas d'exception mais corrompt silencieusement les
        // caractères accentués (ici 'é' = 0xE9 en Windows-1252/Latin-1).
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);
        var ligne = $"{EnTete}\nFatima;Souléy;MAT-01;2012-03-15;Féminin;Niamey;École X\n";
        var octetsAnsi = ligne.Select(c => (byte)c).ToArray();

        await vm.ImporterAsync(octetsAnsi);

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Souléy", eleves.Creations[0].Nom);
        Assert.Equal("Féminin", eleves.Creations[0].Sexe);
        Assert.Equal("École X", eleves.Creations[0].EtablissementPrecedent);
    }

    [Fact]
    public async Task UnFichierAvecUnBomUtf8EstDecodeSansLaisserLeBomDansLePremierChamp()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var contenu = bom.Concat(Csv("Fatima;Souley;MAT-01;2012-03-15;;;")).ToArray();

        await vm.ImporterAsync(contenu);

        Assert.Equal(1, vm.NombreReussis);
        Assert.Equal("Fatima", eleves.Creations[0].Prenom);
    }

    [Fact]
    public async Task TerminerFermeAvecVraiSeulementSiAuMoinsUneLigneAReussi()
    {
        var eleves = new FakeEleveRepository();
        var vm = CreerVm(eleves);
        await vm.ImporterAsync(Csv("Fatima;Souley;MAT-01;2012-03-15;;;"));

        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        vm.TerminerCommand.Execute(null);

        Assert.True(resultat);
    }
}
