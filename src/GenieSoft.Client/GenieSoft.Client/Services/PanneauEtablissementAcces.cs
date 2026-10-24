using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>Ce qu'affiche le panneau de gauche des écrans d'accès (connexion, mot de passe oublié, première connexion).</summary>
public sealed record PanneauEtablissementAcces(string NomEtablissement, string LocalisationEtablissement, string TexteDerniereSynchronisation)
{
    /// <summary>Lit l'établissement du poste, l'année scolaire en cours et la dernière synchronisation. Jamais bloquant : un poste neuf,
    /// pas encore synchronisé, affiche un repli discret plutôt qu'une erreur.</summary>
    public static async Task<PanneauEtablissementAcces> ChargerAsync(
        IEtablissementRepository etablissements, IAnneeScolaireRepository annees, IJournalSynchronisationRepository journal, CancellationToken ct)
    {
        string nom;
        string localisation;
        try
        {
            var etablissement = await etablissements.ObtenirEtablissementAsync(ct);
            nom = etablissement.Nom;

            var liste = await annees.ObtenirAnneesScolairesAsync(ct);
            var aujourdHui = DateTime.Today;
            var anneeActive = liste.FirstOrDefault(a => a.DateDebut.Date <= aujourdHui && aujourdHui <= a.DateFin.Date);

            var lieu = string.Join(", ", new[] { etablissement.Ville, etablissement.Region }.Where(s => !string.IsNullOrWhiteSpace(s)));
            localisation = (lieu.Length > 0, anneeActive) switch
            {
                (true, not null) => $"{lieu} · Année scolaire {anneeActive.Libelle}",
                (true, null) => lieu,
                (false, not null) => $"Année scolaire {anneeActive.Libelle}",
                (false, null) => string.Empty,
            };
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            nom = "Établissement";
            localisation = string.Empty;
        }

        string synchronisation;
        try
        {
            var derniere = await journal.ObtenirDerniereSynchronisationReussieAsync(ct);
            synchronisation = derniere is null
                ? "Aucune synchronisation effectuée."
                : $"Synchronisé le {derniere.Value.ToLocalTime():dd/MM/yyyy HH:mm}";
        }
        catch (Exception ex) when (ex is AppelApiEchoueException or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            synchronisation = "—";
        }

        return new PanneauEtablissementAcces(nom, localisation, synchronisation);
    }
}
