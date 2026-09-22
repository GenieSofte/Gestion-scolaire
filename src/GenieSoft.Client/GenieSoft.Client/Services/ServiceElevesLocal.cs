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

/// <summary>
/// Implémentation locale (SQLite) d'IEleveRepository, en remplacement de
/// ServiceEleves (HTTP) — même patron que ServiceAuthLocale : compose un
/// repository local sur GenieSoftLocalDbContext et adapte les entités du
/// domaine vers les DTO attendus par ce contrat.
/// </summary>
public sealed class ServiceElevesLocal : IEleveRepository
{
    public async Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleves = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        return eleves
            .Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.Sexe, e.DateNaissance))
            .ToList();
    }

    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = new Eleve(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NumeroMatricule, requete.Prenom, requete.Nom,
            requete.DateNaissance, requete.StatutEleveId, requete.Sexe);

        repository.Ajouter(eleve);
        await contexte.SaveChangesAsync(ct);

        return eleve.Id;
    }

    /// <summary>
    /// Miroir local de ChangerStatutEleveHandler (Application), simplifié :
    /// change le statut et sauvegarde, sans écrire d'entrée
    /// HistoriqueStatutEleve — aucun repository local équivalent n'existe
    /// encore côté client (lot 3a n'a câblé qu'Élèves Liste + Nouveau).
    /// Point de vigilance documenté : câbler l'historique de statut avant
    /// de considérer ce chemin fonctionnellement complet.
    /// </summary>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = await repository.ObtenirParIdAsync(eleveId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        eleve.ChangerStatut(nouveauStatutId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = await repository.ObtenirParIdAsync(eleveId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        eleve.Modifier(requete.Prenom, requete.Nom, requete.DateNaissance, requete.Sexe, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
