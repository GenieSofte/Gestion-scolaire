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
            .Select(e => new EleveApiDto(e.Id, e.NumeroMatricule, e.Prenom, e.Nom, e.StatutEleveId, e.Actif, e.Sexe, e.DateNaissance,
                e.LieuNaissance, e.EtablissementPrecedent, e.PhotoNomFichier))
            .ToList();
    }

    public async Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = new Eleve(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.NumeroMatricule, requete.Prenom, requete.Nom,
            requete.DateNaissance, requete.StatutEleveId, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier);

        repository.Ajouter(eleve);
        await contexte.SaveChangesAsync(ct);

        return eleve.Id;
    }

    /// <summary>
    /// Miroir local de ChangerStatutEleveHandler (Application) : change le
    /// statut et écrit l'entrée HistoriqueStatutEleve (codes ancien/nouveau)
    /// dans la même sauvegarde, donc dans la même transaction que l'outbox.
    /// </summary>
    public async Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var statuts = new LocalStatutEleveRepository(contexte);
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var eleve = await repository.ObtenirParIdAsync(eleveId, etablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        var ancien = await statuts.ObtenirParIdAsync(eleve.StatutEleveId, ct)
            ?? throw new DomainException("Statut introuvable.");
        var nouveau = await statuts.ObtenirParIdAsync(nouveauStatutId, ct)
            ?? throw new DomainException("Statut introuvable.");

        var maintenant = DateTime.UtcNow;
        eleve.ChangerStatut(nouveauStatutId, nouveau.CompteCommeActif, maintenant);
        contexte.HistoriquesStatutsEleves.Add(new HistoriqueStatutEleve(
            etablissementId, eleveId, ancien.Code, nouveau.Code, maintenant, SessionUtilisateur.UtilisateurId));
        await contexte.SaveChangesAsync(ct);
    }

    public async Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEleveRepository(contexte);
        var eleve = await repository.ObtenirParIdAsync(eleveId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Élève introuvable.");

        eleve.Modifier(
            requete.Prenom, requete.Nom, requete.DateNaissance, requete.Sexe,
            requete.LieuNaissance, requete.EtablissementPrecedent, requete.PhotoNomFichier, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
