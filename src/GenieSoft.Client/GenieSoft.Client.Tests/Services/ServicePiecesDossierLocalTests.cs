using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Paramètres › Pièces du dossier (RAPPORT.md §159) sur une vraie base SQLite locale.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServicePiecesDossierLocalTests : IDisposable
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private readonly ServicePiecesDossierLocal _service = new();

    public ServicePiecesDossierLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<Guid> NouvelleEcoleAsync(params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        contexte.Etablissements.Add(etablissement);
        await contexte.SaveChangesAsync(Ct);
        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Secrétariat", permissions);
        return etablissement.Id;
    }

    [Fact]
    public async Task Ajouter_modifier_puis_retirer_une_piece_sans_aucune_piece_d_office()
    {
        await NouvelleEcoleAsync(CodesPermission.TypeDocumentCreer);

        await _service.AjouterAsync("  Extrait   de naissance ", true, Ct);
        var pieces = await _service.ObtenirAsync(Ct);
        var extrait = pieces.Single(p => p.Nom == "Extrait de naissance");
        Assert.True(extrait.Obligatoire);
        Assert.DoesNotContain(pieces, p => p.Systeme); // aucune pièce d'office

        // Pas de doublon ; le certificat de nationalité, l'école l'enregistre elle-même.
        await Assert.ThrowsAsync<DomainException>(() => _service.AjouterAsync("extrait de naissance", false, Ct));
        await _service.AjouterAsync("Certificat de nationalité", true, Ct);
        Assert.Contains(await _service.ObtenirAsync(Ct), p => p.Nom == "Certificat de nationalité" && !p.Systeme);

        await _service.ModifierAsync(extrait.Id, "Acte de naissance", false, Ct);
        Assert.False((await _service.ObtenirAsync(Ct)).Single(p => p.Id == extrait.Id).Obligatoire);

        await _service.RetirerAsync(extrait.Id, Ct);
        Assert.DoesNotContain(await _service.ObtenirAsync(Ct), p => p.Id == extrait.Id);
    }

    [Fact]
    public async Task Sans_le_droit_la_liste_se_consulte_seulement()
    {
        await NouvelleEcoleAsync(CodesPermission.TypeDocumentConsulter);

        Assert.Empty(await _service.ObtenirAsync(Ct)); // école neuve : aucune pièce d'office, la lecture est permise

        await Assert.ThrowsAsync<DomainException>(() => _service.AjouterAsync("Photo", true, Ct));
    }
}
