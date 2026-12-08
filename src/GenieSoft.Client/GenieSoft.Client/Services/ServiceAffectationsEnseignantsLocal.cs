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

/// <summary>Implémentation locale (SQLite) d'IAffectationEnseignantRepository.</summary>
public sealed class ServiceAffectationsEnseignantsLocal : IAffectationEnseignantRepository
{
    public async Task<IReadOnlyList<AffectationEnseignantApiDto>> ObtenirAffectationsEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAffectationEnseignantRepository(contexte);
        var affectations = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);

        // !EstSupprime (Point 7.3 de l'audit, 2026-10-19) : même filtre que
        // ObtenirAffectationsEnseignantsHandler côté serveur — une affectation archivée
        // (ancien titulaire remplacé) ne doit plus jamais être renvoyée.
        return affectations.Where(a => !a.EstSupprime).Select(a => new AffectationEnseignantApiDto(
            a.Id, a.EnseignantId, a.ClasseId, a.MatiereId, a.AnneeScolaireId,
            a.Coefficient, a.HeuresParSemaine, a.ProfesseurPrincipal)).ToList();
    }

    public async Task<Guid> CreerAffectationEnseignantAsync(CreerAffectationEnseignantApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AffectationEnseignantCreer, GardeDroits.MessageRefus("créer une affectation d'enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        await CoherenceLocale.VerifierAffectationAsync(contexte, requete.EnseignantId, requete.ClasseId, requete.MatiereId, requete.AnneeScolaireId, ct);
        var repository = new LocalAffectationEnseignantRepository(contexte);
        var affectation = new AffectationEnseignant(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EnseignantId, requete.ClasseId, requete.MatiereId, requete.AnneeScolaireId,
            requete.Coefficient, requete.HeuresParSemaine, requete.ProfesseurPrincipal);

        repository.Ajouter(affectation);
        await contexte.SaveChangesAsync(ct);

        return affectation.Id;
    }

    /// <summary>Archive (supprime logiquement) une affectation — même permission que la
    /// création (Point 7.3 de l'audit, 2026-10-19) : utilisée pour désactiver l'ancien
    /// titulaire d'une classe avant d'en créer un nouveau.</summary>
    public async Task ArchiverAffectationEnseignantAsync(Guid affectationEnseignantId, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.AffectationEnseignantCreer, GardeDroits.MessageRefus("archiver une affectation d'enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalAffectationEnseignantRepository(contexte);
        var affectation = await repository.ObtenirParIdAsync(affectationEnseignantId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Affectation introuvable.");

        affectation.MarquerSupprime(SessionUtilisateur.UtilisateurId, DateTime.UtcNow);
        await contexte.SaveChangesAsync(ct);
    }
}
