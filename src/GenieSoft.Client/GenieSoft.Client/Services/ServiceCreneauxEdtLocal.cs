using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'ICreneauEdtRepository (Client.Services).</summary>
public sealed class ServiceCreneauxEdtLocal : ICreneauEdtRepository
{
    public async Task<IReadOnlyList<CreneauEdtApiDto>> ObtenirCreneauxAsync(Guid? classeId, Guid? enseignantId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneaux = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        var filtres = creneaux.AsEnumerable();
        if (classeId.HasValue) filtres = filtres.Where(c => c.ClasseId == classeId.Value);
        if (enseignantId.HasValue) filtres = filtres.Where(c => c.EnseignantId == enseignantId.Value);

        return filtres.Select(c => new CreneauEdtApiDto(c.Id, c.ClasseId, c.MatiereId, c.EnseignantId, c.AnneeScolaireId, c.JourSemaine, c.HeureDebut, c.HeureFin, c.Salle)).ToList();
    }

    public async Task<Guid> CreerCreneauAsync(CreerCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtCreer, GardeDroits.MessageRefus("créer un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = new CreneauEdt(
            ConfigurationClient.Actuelle.EtablissementId, requete.ClasseId, requete.MatiereId, requete.EnseignantId,
            requete.AnneeScolaireId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle);

        repository.Ajouter(creneau);
        await contexte.SaveChangesAsync(ct);
        return creneau.Id;
    }

    public async Task ModifierCreneauAsync(Guid creneauId, ModifierCreneauApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtModifier, GardeDroits.MessageRefus("modifier un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        creneau.Modifier(requete.MatiereId, requete.EnseignantId, requete.JourSemaine, requete.HeureDebut, requete.HeureFin, requete.Salle, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ArchiverCreneauAsync(Guid creneauId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.CreneauEdtArchiver, GardeDroits.MessageRefus("archiver un créneau"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalCreneauEdtRepository(contexte);
        var creneau = await repository.ObtenirParIdAsync(creneauId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Créneau introuvable.");

        creneau.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
