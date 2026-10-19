using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IDocumentGenereRepository, en remplacement de ServiceDocumentsGeneres
/// (HTTP) — compose LocalDocumentGenereRepository, déjà posé par le collègue avec sa preuve de synchro bout en
/// bout. CheminFichier reste toujours null ici, comme côté serveur : aucun transfert de fichier n'existe, le
/// contenu téléchargeable est reconstruit côté client (voir DocumentsViewModel.ConstruireDocumentTexte).</summary>
public sealed class ServiceDocumentsGeneresLocal : IDocumentGenereRepository
{
    public async Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalDocumentGenereRepository(contexte);
        var documents = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return documents.Select(d => new DocumentGenereApiDto(
            d.Id, d.EleveId, d.TypeDocument, d.CheminFichier, d.GenereLe, d.GenerePar)).ToList();
    }

    public async Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DocumentGenereCreer, GardeDroits.MessageRefus("créer un document généré"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalDocumentGenereRepository(contexte);
        var document = new DocumentGenere(
            ConfigurationClient.Actuelle.EtablissementId, requete.EleveId, requete.TypeDocument, SessionUtilisateur.UtilisateurId);

        repository.Ajouter(document);
        await contexte.SaveChangesAsync(ct);

        return document.Id;
    }

    public async Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.DocumentGenereSupprimer, GardeDroits.MessageRefus("supprimer un document généré"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalDocumentGenereRepository(contexte);
        var document = await repository.ObtenirParIdAsync(id, ConfigurationClient.Actuelle.EtablissementId, ct);
        if (document is null) return;

        repository.Supprimer(document);
        await contexte.SaveChangesAsync(ct);
    }
}
