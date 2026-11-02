using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Configuration;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Implémentation locale (SQLite) d'IEnseignantRepository, en remplacement de ServiceEnseignants (HTTP).</summary>
public sealed class ServiceEnseignantsLocal : IEnseignantRepository
{
    public async Task<IReadOnlyList<EnseignantApiDto>> ObtenirEnseignantsAsync(CancellationToken ct)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var repositoryMatieres = new LocalEnseignantMatiereRepository(contexte);
        var enseignants = await repository.ObtenirTousAsync(ConfigurationClient.Actuelle.EtablissementId, ct);
        var matieresParEnseignant = (await repositoryMatieres.ObtenirToutesAsync(ConfigurationClient.Actuelle.EtablissementId, ct))
            .GroupBy(em => em.EnseignantId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(em => em.MatiereId).ToList());

        return enseignants.Select(e => new EnseignantApiDto(
            e.Id, e.Prenom, e.Nom, e.StatutEnseignantId, e.Actif,
            e.CodeEnseignant, e.Sexe, e.Telephone, e.Qualification, e.Specialite,
            e.Email, matieresParEnseignant.GetValueOrDefault(e.Id, []), e.UtilisateurId, e.NumeroCarteIdentite, e.AnneesExperience)).ToList();
    }

    public async Task<Guid> CreerEnseignantAsync(CreerEnseignantApiRequest requete, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EnseignantCreer, GardeDroits.MessageRefus("enregistrer un enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var repositoryMatieres = new LocalEnseignantMatiereRepository(contexte);
        var enseignant = new Enseignant(
            ConfigurationClient.Actuelle.EtablissementId,
            requete.Prenom, requete.Nom, requete.StatutEnseignantId,
            requete.CodeEnseignant, requete.Sexe, requete.Telephone, requete.Qualification, requete.Specialite, requete.Email,
            requete.NumeroCarteIdentite, requete.AnneesExperience);

        repository.Ajouter(enseignant);
        foreach (var matiereId in (requete.MatiereIds ?? []).Distinct())
            repositoryMatieres.Ajouter(new EnseignantMatiere(ConfigurationClient.Actuelle.EtablissementId, enseignant.Id, matiereId));

        await contexte.SaveChangesAsync(ct);

        return enseignant.Id;
    }

    public async Task ModifierEnseignantAsync(Guid enseignantId, ModifierEnseignantApiRequest requete, CancellationToken ct)
    {
        // RAPPORT.md §108 : ce garde manquait — tout utilisateur connecté pouvait modifier un enseignant, seul le serveur refusait, à la synchronisation.
        GardeDroits.Exiger(CodesPermission.EnseignantModifier, GardeDroits.MessageRefus("modifier un enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var repositoryMatieres = new LocalEnseignantMatiereRepository(contexte);
        var enseignant = await repository.ObtenirParIdAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");

        var existantes = requete.MatiereIds is null
            ? []
            : await repositoryMatieres.ObtenirParEnseignantAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, ct);
        var champsModifies = ChampsModifies(enseignant, requete, existantes);
        var nomAvant = $"{enseignant.Prenom} {enseignant.Nom}";

        enseignant.Modifier(
            requete.Prenom, requete.Nom, requete.StatutEnseignantId, requete.Sexe,
            requete.Telephone, requete.Qualification, requete.Specialite, requete.Email,
            requete.NumeroCarteIdentite, requete.AnneesExperience, DateTime.UtcNow);

        if (requete.MatiereIds is { } nouveauxIds)
        {
            foreach (var existante in existantes.Where(e => !nouveauxIds.Contains(e.MatiereId)))
                repositoryMatieres.Supprimer(existante);

            var idsExistants = existantes.Select(e => e.MatiereId).ToHashSet();
            foreach (var id in nouveauxIds.Distinct().Where(id => !idsExistants.Contains(id)))
                repositoryMatieres.Ajouter(new EnseignantMatiere(ConfigurationClient.Actuelle.EtablissementId, enseignantId, id));
        }

        // Seuls les NOMS des champs modifiés sont consignés, jamais leurs valeurs (téléphone, email : données personnelles). L'enseignant est désigné par son nom d'AVANT la modification.
        if (champsModifies.Count > 0)
        {
            JournalAuditDecisions.Ajouter(contexte, ActionsAudit.Modification, nameof(Enseignant), enseignantId,
                new Dictionary<string, object?> { ["Enseignant"] = nomAvant, ["Champs"] = string.Join(", ", champsModifies) }, module: ModulesAudit.Enseignant);
        }

        await contexte.SaveChangesAsync(ct);
    }

    public async Task ChangerStatutActifEnseignantAsync(Guid enseignantId, bool actif, CancellationToken ct)
    {
        GardeDroits.Exiger(CodesPermission.EnseignantDesactiver,
            GardeDroits.MessageRefus(actif ? "réactiver un enseignant" : "archiver un enseignant"));

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var repository = new LocalEnseignantRepository(contexte);
        var enseignant = await repository.ObtenirParIdAsync(enseignantId, ConfigurationClient.Actuelle.EtablissementId, ct)
            ?? throw new DomainException("Enseignant introuvable.");

        if (enseignant.Actif == actif)
        {
            // Déjà dans l'état demandé (autre poste synchronisé entre-temps) : rien à écrire, rien à consigner.
            return;
        }

        if (actif) enseignant.Activer(DateTime.UtcNow);
        else enseignant.Desactiver(DateTime.UtcNow);

        JournalAuditDecisions.Ajouter(contexte, actif ? ActionsAudit.Restauration : ActionsAudit.Archivage, nameof(Enseignant), enseignantId,
            new Dictionary<string, object?> { ["Enseignant"] = $"{enseignant.Prenom} {enseignant.Nom}", ["Statut"] = actif ? "Actif" : "Archivé" },
            new Dictionary<string, object?> { ["Statut"] = actif ? "Archivé" : "Actif" }, ModulesAudit.Enseignant);
        await contexte.SaveChangesAsync(ct);
    }

    /// <summary>Noms lisibles des champs que la requête va réellement changer (comparaison avant l'écriture).</summary>
    private static List<string> ChampsModifies(Enseignant enseignant, ModifierEnseignantApiRequest requete, IReadOnlyList<EnseignantMatiere> matieresExistantes)
    {
        static string? Vide(string? texte) => string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();

        var champs = new List<string>();
        if (enseignant.Prenom != requete.Prenom) champs.Add("Prénom");
        if (enseignant.Nom != requete.Nom) champs.Add("Nom");
        if (enseignant.StatutEnseignantId != requete.StatutEnseignantId) champs.Add("Statut");
        if (Vide(enseignant.Sexe) != Vide(requete.Sexe)) champs.Add("Sexe");
        if (Vide(enseignant.Telephone) != Vide(requete.Telephone)) champs.Add("Téléphone");
        if (Vide(enseignant.Qualification) != Vide(requete.Qualification)) champs.Add("Qualification");
        if (Vide(enseignant.Specialite) != Vide(requete.Specialite)) champs.Add("Spécialité");
        if (Vide(enseignant.Email) != Vide(requete.Email)) champs.Add("Email");
        if (Vide(enseignant.NumeroCarteIdentite) != Vide(requete.NumeroCarteIdentite)) champs.Add("Numéro de carte d'identité");
        if (enseignant.AnneesExperience != requete.AnneesExperience) champs.Add("Années d'expérience");
        if (requete.MatiereIds is { } nouvelles
            && !nouvelles.Distinct().ToHashSet().SetEquals(matieresExistantes.Select(m => m.MatiereId)))
        {
            champs.Add("Matières enseignées");
        }

        return champs;
    }
}
