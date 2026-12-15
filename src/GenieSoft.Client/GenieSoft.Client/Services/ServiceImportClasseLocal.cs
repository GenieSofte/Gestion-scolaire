using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Client.ViewModels.ImportClasse;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Services;

public sealed record ResultatImportClasse(Guid ImportId, int Crees, int Parents, decimal MontantFrais);

public sealed record ResultatAnnulationImport(int Annules, IReadOnlyList<string> Bloques);

/// <summary>Travail 19c-19d : écrit un import de classe en UNE transaction (élèves, inscriptions, parents, frais, journal, outbox),
/// et l'annule pendant 7 jours pour les élèves sans paiement, note ni présence (suppression logique, synchronisée).</summary>
public static class ServiceImportClasseLocal
{
    public const string TypeEntite = "ImportClasse";
    public const int JoursAnnulation = 7;

    public static async Task<ResultatImportClasse> ImporterAsync(
        Guid classeId, IReadOnlyList<LigneImportClasse> lignes, bool sansFrais, bool forcerCapacite, string nomFichier, string empreinte,
        CancellationToken ct, Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        GardeDroits.Exiger(CodesPermission.EleveCreer, GardeDroits.MessageRefus("importer des élèves"));
        GardeDroits.Exiger(CodesPermission.InscriptionCreer, GardeDroits.MessageRefus("inscrire des élèves"));
        var aCreer = lignes.Where(l => l.SeraCree).ToList();
        if (aCreer.Count == 0) throw new DomainException("Aucune ligne à importer : corrigez ou choisissez « Créer » pour au moins une ligne.");
        if (aCreer.Any(l => l.Sexe is null || l.DateNaissance is null || l.Nom.Length == 0 || l.Prenom.Length == 0))
            throw new DomainException("Une ligne à importer est incomplète : revérifiez le fichier.");

        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var etablissementId = ConfigurationClient.Actuelle.EtablissementId;
        var classe = await contexte.Classes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == classeId && c.EtablissementId == etablissementId && !c.EstSupprime, ct)
            ?? throw new DomainException("Cette classe n'existe plus : choisissez-en une autre.");
        var statuts = await contexte.StatutsEleves.AsNoTracking().Where(s => s.EtablissementId == etablissementId || s.EtablissementId == null).ToListAsync(ct);
        var statutActif = (statuts.FirstOrDefault(s => s.Code == "ACTIF") ?? statuts.FirstOrDefault(s => s.CompteCommeActif))?.Id
            ?? throw new DomainException("Aucun statut « actif » n'est configuré : impossible d'importer.");

        if (classe.Capacite is { } capacite)
        {
            var effectif = await contexte.Inscriptions.CountAsync(i => i.ClasseId == classeId && !i.EstSupprime, ct);
            if (effectif + aCreer.Count > capacite && !(forcerCapacite && GardeDroits.Autorise(CodesPermission.EtablissementModifier)))
                throw new DomainException($"La classe {classe.Nom} est complète ({capacite} places, {effectif} inscrits) : "
                    + $"{effectif + aCreer.Count - capacite} élève(s) dépasseraient la capacité.");
        }

        // Matricules : revérifiés ici (le fichier a pu être corrigé dans l'aperçu), les vides sont attribués d'un coup.
        var existants = new HashSet<string>(
            await contexte.Eleves.AsNoTracking().Where(e => e.EtablissementId == etablissementId).Where(e => e.NumeroMatricule != null).Select(e => e.NumeroMatricule!.Trim().ToUpper()).ToListAsync(ct),
            StringComparer.OrdinalIgnoreCase);
        foreach (var l in aCreer.Where(l => l.Matricule.Length > 0))
            if (!existants.Add(l.Matricule.Trim().ToUpperInvariant()))
                throw new DomainException($"Ligne {l.NumeroLigne} : le matricule {l.Matricule} est déjà attribué.");
        var vides = aCreer.Count(l => l.Matricule.Length == 0);
        var numeros = new Queue<string>();
        if (vides > 0)
        {
            var etablissement = await contexte.Etablissements.AsNoTracking().FirstOrDefaultAsync(e => e.Id == etablissementId, ct);
            // §221 : en numérotation manuelle, les lignes sans matricule créent des élèves sans matricule.
            if (etablissement is { GenerationMatriculeAutomatique: true })
                foreach (var n in await ServiceMatriculesLocal.ReserverPlusieursAsync(contexte, etablissement, vides, ct)) numeros.Enqueue(n);
        }

        // Un même téléphone = un même parent (frères et sœurs regroupés), y compris un parent déjà en base.
        var tuteurs = (await contexte.Tuteurs.Where(t => t.EtablissementId == etablissementId && !t.EstSupprime).ToListAsync(ct))
            .GroupBy(t => ControleImportClasse.NormaliserTelephone(t.TelephonePrincipal) ?? t.TelephonePrincipal).ToDictionary(g => g.Key, g => g.First());
        var parentsCrees = 0;
        var inscriptions = new List<Inscription>();
        var eleveIds = new List<Guid>();
        foreach (var l in aCreer)
        {
            var eleve = new Eleve(etablissementId, l.Matricule.Length > 0 ? l.Matricule.Trim() : numeros.TryDequeue(out var n) ? n : null, l.Prenom, l.Nom,
                l.DateNaissance!.Value, statutActif, l.Sexe, l.LieuNaissance, l.EtablissementPrecedent, null, null);
            contexte.Eleves.Add(eleve);
            eleveIds.Add(eleve.Id);
            var inscription = new Inscription(etablissementId, eleve.Id, classe.AnneeScolaireId, classeId, TypeInscription.Nouvelle);
            contexte.Inscriptions.Add(inscription);
            inscriptions.Add(inscription);

            if (l.TelephoneTuteur is { } tel)
            {
                if (!tuteurs.TryGetValue(tel, out var tuteur))
                {
                    var (nomParent, prenomParent) = l.NomTuteur is { } np ? ColonnesImport.SeparerNomComplet(np) : (l.Nom, "");
                    tuteur = new Tuteur(etablissementId, prenomParent.Length > 0 ? prenomParent : "Parent", nomParent, tel, estPayeur: true);
                    contexte.Tuteurs.Add(tuteur);
                    tuteurs[tel] = tuteur;
                    parentsCrees++;
                }
                contexte.ElevesTuteurs.Add(new EleveTuteur(etablissementId, eleve.Id, tuteur.Id, contactUrgence: true, ordrePriorite: 1));
            }
        }

        var frais = sansFrais ? [] : await FacturationAutomatiqueLocale.AppliquerAsync(contexte, etablissementId, inscriptions, "import", ct);
        var importId = Guid.NewGuid();
        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Creation, TypeEntite, importId, new Dictionary<string, object?>
        {
            ["Classe"] = classe.Nom, ["Fichier"] = nomFichier, ["Empreinte"] = empreinte,
            ["Crees"] = aCreer.Count, ["Ignores"] = lignes.Count(l => l.Statut == StatutLigneImport.AVerifier && !l.SeraCree),
            ["EnErreur"] = lignes.Count(l => l.Statut == StatutLigneImport.ACorriger), ["SansFrais"] = sansFrais, ["Eleves"] = eleveIds,
        }, module: ModulesAudit.Eleve);

        await contexte.SaveChangesAsync(ct);
        return new ResultatImportClasse(importId, aCreer.Count, parentsCrees, frais.Sum(f => f.MontantTotal - f.MontantReduction));
    }

    public static async Task<ResultatAnnulationImport> AnnulerAsync(Guid importId, CancellationToken ct, Func<GenieSoftLocalDbContext>? ouvrir = null)
    {
        GardeDroits.Exiger(CodesPermission.EleveCreer, GardeDroits.MessageRefus("annuler un import"));
        GardeDroits.Exiger(CodesPermission.EleveChangerStatut, GardeDroits.MessageRefus("annuler un import"));
        await using var contexte = (ouvrir ?? GenieSoftLocalDbContext.OuvrirBaseParDefaut)();
        var journal = await contexte.JournauxAudit.AsNoTracking()
            .FirstOrDefaultAsync(j => j.TypeEntite == TypeEntite && j.EntiteId == importId && j.Action == ActionsAudit.Creation, ct)
            ?? throw new DomainException("Cet import est introuvable sur ce poste.");
        if (await contexte.JournauxAudit.AnyAsync(j => j.TypeEntite == TypeEntite && j.EntiteId == importId && j.Action == ActionsAudit.Annulation, ct))
            throw new DomainException("Cet import a déjà été annulé.");
        if (DateTime.UtcNow - journal.Horodatage > TimeSpan.FromDays(JoursAnnulation))
            throw new DomainException($"Un import ne peut être annulé que pendant {JoursAnnulation} jours.");

        var ids = JsonDocument.Parse(journal.NouvellesValeurs ?? "{}").RootElement.TryGetProperty("Eleves", out var p)
            ? p.EnumerateArray().Select(e => e.GetGuid()).ToList() : [];
        var eleves = await contexte.Eleves.Where(e => ids.Contains(e.Id) && !e.EstSupprime).ToListAsync(ct);
        var avecPaiement = (await contexte.Paiements.Where(x => ids.Contains(x.EleveId)).Select(x => x.EleveId).Distinct().ToListAsync(ct)).ToHashSet();
        var avecNote = (await contexte.Notes.Where(x => ids.Contains(x.EleveId) && !x.EstSupprime).Select(x => x.EleveId).Distinct().ToListAsync(ct)).ToHashSet();
        var avecPresence = (await contexte.Presences.Where(x => ids.Contains(x.EleveId) && !x.EstSupprime).Select(x => x.EleveId).Distinct().ToListAsync(ct)).ToHashSet();

        var maintenant = DateTime.UtcNow;
        var auteur = SessionUtilisateur.UtilisateurId;
        var bloques = new List<string>();
        var annules = new List<Guid>();
        foreach (var eleve in eleves)
        {
            var raison = avecPaiement.Contains(eleve.Id) ? "a déjà un paiement" : avecNote.Contains(eleve.Id) ? "a déjà des notes"
                : avecPresence.Contains(eleve.Id) ? "a déjà des présences" : null;
            if (raison is not null) { bloques.Add($"{eleve.Nom} {eleve.Prenom} : {raison}"); continue; }
            eleve.MarquerSupprime(auteur, maintenant);
            annules.Add(eleve.Id);
        }
        foreach (var i in await contexte.Inscriptions.Where(x => annules.Contains(x.EleveId) && !x.EstSupprime).ToListAsync(ct)) i.MarquerSupprime(auteur, maintenant);
        foreach (var e in await contexte.Echeanciers.Where(x => annules.Contains(x.EleveId) && !x.EstSupprime).ToListAsync(ct)) e.MarquerSupprime(auteur, maintenant);
        foreach (var l in await contexte.ElevesTuteurs.Where(x => annules.Contains(x.EleveId) && !x.EstSupprime).ToListAsync(ct)) l.MarquerSupprime(auteur, maintenant);

        JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Annulation, TypeEntite, importId,
            new Dictionary<string, object?> { ["Annules"] = annules.Count, ["Bloques"] = bloques.Count }, module: ModulesAudit.Eleve);
        await contexte.SaveChangesAsync(ct);
        return new ResultatAnnulationImport(annules.Count, bloques);
    }
}
