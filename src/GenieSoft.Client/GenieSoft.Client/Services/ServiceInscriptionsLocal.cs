using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IInscriptionRepository, en remplacement de ServiceInscriptions (HTTP).</summary>
public sealed class ServiceInscriptionsLocal : IInscriptionRepository
{
    public async Task<IReadOnlyList<InscriptionApiDto>> ObtenirInscriptionsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);
        var inscriptions = await repository.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        if (await PerimetreSession.ObtenirAsync(contexte, ct) is { } perimetre)
            inscriptions = inscriptions.Where(i => perimetre.PeutVoirClasse(i.ClasseId)).ToList();

        return inscriptions.Select(i => new InscriptionApiDto(
            i.Id, i.EleveId, i.AnneeScolaireId, i.ClasseId, (TypeInscriptionApi)i.TypeInscription, (StatutInscriptionApi)i.StatutInscription,
            i.DateCreation)).ToList();
    }

    public async Task<Guid> CreerInscriptionAsync(CreerInscriptionApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.InscriptionCreer, GardeDroits.MessageRefus("créer une inscription"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalInscriptionRepository(contexte);

        if (await repository.ExisteInscriptionPourAnneeAsync(requete.EleveId, requete.AnneeScolaireId, ConfigurationClient.Actuelle.EtablissementId, ct))
            throw new DomainException("Cet élève a déjà une inscription pour cette année scolaire.");

        await CoherenceLocale.VerifierInscriptionAsync(contexte, requete.ClasseId, requete.AnneeScolaireId, ct);
        var depassement = await VerifierCapaciteAsync(contexte, requete, ct);

        var inscription = new Inscription(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.EleveId, requete.AnneeScolaireId, requete.ClasseId, (TypeInscription)requete.TypeInscription);

        repository.Ajouter(inscription);
        if (depassement is { } d)
        {
            // Même transaction que l'inscription : pas de dépassement sans trace, pas de trace sans inscription.
            var eleve = await contexte.Eleves.AsNoTracking().FirstOrDefaultAsync(e => e.Id == requete.EleveId, ct);
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.DepassementCapacite, nameof(Inscription), inscription.Id,
                new Dictionary<string, object?>
                {
                    ["Eleve"] = eleve is null ? null : $"{eleve.Prenom} {eleve.Nom}",
                    ["Classe"] = d.ClasseNom,
                    ["Effectif"] = d.Effectif + 1,
                    ["Capacite"] = d.Capacite,
                },
                module: ModulesAudit.Eleve);
        }

        // Finances, Travail 2a : les frais obligatoires de la classe, dans la même transaction que l'inscription.
        await FacturationAutomatiqueLocale.AppliquerAsync(contexte, ConfigurationClient.Actuelle.EtablissementId, [inscription], "inscription", ct);

        await contexte.SaveChangesAsync(ct);

        return inscription.Id;
    }

    /// <summary>
    /// Capacité de la classe (RAPPORT.md §136) : une classe sans capacité n'a pas de limite. Classe complète : refus, sauf si l'administrateur
    /// confirme le dépassement (<see cref="CreerInscriptionApiRequest.ForcerDepassementCapacite"/>), qui est alors renvoyé pour être journalisé.
    /// Contrôlé sur le poste seulement : deux postes hors ligne peuvent chacun remplir la dernière place, et le serveur accepte les deux plutôt
    /// que de perdre une inscription réelle.
    /// </summary>
    private static async Task<ClasseCompleteException?> VerifierCapaciteAsync(
        GenieSoftLocalDbContext contexte, CreerInscriptionApiRequest requete, CancellationToken ct)
    {
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == requete.ClasseId, ct);
        if (classe?.Capacite is not { } capacite)
            return null;

        var effectif = await contexte.Inscriptions.CountAsync(i => i.ClasseId == requete.ClasseId, ct);
        if (effectif < capacite)
            return null;

        var peutForcer = GardeDroits.Autorise(CodesPermission.EtablissementModifier);
        var complete = new ClasseCompleteException(classe.Nom, effectif, capacite, peutForcer);
        if (!requete.ForcerDepassementCapacite || !peutForcer)
            throw complete;

        return complete;
    }
}
