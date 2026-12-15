using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Les noms de l'écran des anomalies (RAPPORT.md §225) : la personne, sinon l'élève concerné, sinon le nom ou le libellé ;
/// rien pour un enregistrement absent du poste, une table inconnue ou une autre école.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceLibellesEnregistrementsLocalTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Chaque_enregistrement_est_nomme_et_rien_ne_sort_d_une_autre_ecole()
    {
        Guid eleveId, inscriptionId, classeId, anneeId, utilisateurId, autreEleveId;
        string libelleAnnee;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var ecole = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
            var voisine = new Etablissement(Guid.NewGuid(), "Collège voisin", Secteur.Prive);
            var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
            var debut = new DateTime(DateTime.Today.Year - (DateTime.Today.Month < 9 ? 1 : 0), 9, 1, 0, 0, 0, DateTimeKind.Utc);
            var annee = new AnneeScolaire(ecole.Id, $"{debut.Year}-{debut.Year + 1}", debut, debut.AddMonths(10));
            var niveau = new NiveauClasse(ecole.Id, "4e", Cycle.College);
            var classe = new Classe(ecole.Id, "4e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            var naissance = new DateTime(2012, 4, 9, 0, 0, 0, DateTimeKind.Utc);
            var awa = new Eleve(ecole.Id, "0152", "Awa", "DIALLO", naissance, statut.Id);
            var autre = new Eleve(voisine.Id, "0001", "Moussa", "TRAORÉ", naissance, statut.Id);
            var inscription = new Inscription(ecole.Id, awa.Id, annee.Id, classe.Id, TypeInscription.Nouvelle);
            var utilisateur = new Utilisateur(ecole.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Halima Issoufou");
            contexte.Etablissements.AddRange(ecole, voisine);
            contexte.AddRange(statut, annee, niveau, classe, awa, autre, inscription, utilisateur);
            await contexte.SaveChangesAsync(Ct);
            ConfigurationClientDeTest.DefinirEtablissement(ecole.Id);
            (eleveId, inscriptionId, classeId, anneeId, utilisateurId, autreEleveId, libelleAnnee) =
                (awa.Id, inscription.Id, classe.Id, annee.Id, utilisateur.Id, autre.Id, annee.Libelle);
        }
        var absent = Guid.NewGuid();

        var noms = await new ServiceLibellesEnregistrementsLocal().ResoudreAsync(
            [("eleve", eleveId), ("inscription", inscriptionId), ("classe", classeId), ("anneescolaire", anneeId), ("utilisateur", utilisateurId),
             ("eleve", autreEleveId), ("eleve", absent), ("tableinconnue", classeId)], Ct);

        Assert.Equal("Awa DIALLO", noms[eleveId]);
        Assert.Equal("Awa DIALLO", noms[inscriptionId]); // l'élève concerné
        Assert.Equal("4e A", noms[classeId]);
        Assert.Equal(libelleAnnee, noms[anneeId]);
        Assert.Equal("Halima Issoufou", noms[utilisateurId]);
        Assert.False(noms.ContainsKey(autreEleveId)); // une autre école : jamais son nom
        Assert.False(noms.ContainsKey(absent));
        Assert.Equal(5, noms.Count);
    }
}
