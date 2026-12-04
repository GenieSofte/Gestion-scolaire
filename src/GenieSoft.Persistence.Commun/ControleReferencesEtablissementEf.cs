using System.Reflection;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun;

/// <summary>
/// Parcourt les clés étrangères que le schéma déclare sur le type de l'entité : une table ou un lien ajoutés plus tard sont couverts
/// d'office. S'y ajoutent les liens que le schéma ne déclare pas (<see cref="LiensSansCle"/>, recensés le 2026-10-30 sur le modèle du
/// serveur). Une fiche liée introuvable n'est pas jugée ici : la contrainte de la base, ou l'écran qui la lit, la refuse.
/// </summary>
public sealed class ControleReferencesEtablissementEf : IControleReferencesEtablissement
{
    /// <summary>Colonnes qui désignent une fiche sans clé étrangère dans le schéma : type qui porte la colonne, colonne, type de la fiche.
    /// <see cref="EntiteBase.SupprimeParId"/> (l'auteur d'une suppression) vaut pour toutes les tables.</summary>
    public static readonly IReadOnlyList<(Type Porteur, string Colonne, Type Cible)> LiensSansCle =
    [
        (typeof(Recu), nameof(Recu.PaiementId), typeof(Paiement)),
        (typeof(NiveauClasse), nameof(NiveauClasse.ModeleBulletinId), typeof(GabaritBulletin)),
        (typeof(GabaritBulletin), nameof(GabaritBulletin.FamilleId), typeof(GabaritBulletin)),
        (typeof(HistoriquePresence), nameof(HistoriquePresence.AncienMotifAbsenceId), typeof(MotifAbsence)),
        (typeof(HistoriquePresence), nameof(HistoriquePresence.NouveauMotifAbsenceId), typeof(MotifAbsence)),
        (typeof(Evaluation), nameof(Evaluation.AnnuleePar), typeof(Utilisateur)),
        (typeof(Note), nameof(Note.NeutraliseePar), typeof(Utilisateur)),
        (typeof(AcceptationConditions), nameof(AcceptationConditions.UtilisateurId), typeof(Utilisateur)),
        (typeof(Enseignant), nameof(Enseignant.UtilisateurId), typeof(Utilisateur)),
        (typeof(EntiteBase), nameof(EntiteBase.SupprimeParId), typeof(Utilisateur)),
        (typeof(Echeancier), nameof(Echeancier.AnneeScolaireId), typeof(AnneeScolaire)),
        (typeof(Echeancier), nameof(Echeancier.EtatChangePar), typeof(Utilisateur)),
        (typeof(Depense), nameof(Depense.AnneeScolaireId), typeof(AnneeScolaire)),
        (typeof(GrilleTarifaire), nameof(GrilleTarifaire.AnneeScolaireId), typeof(AnneeScolaire)),
        (typeof(Remboursement), nameof(Remboursement.AnneeScolaireId), typeof(AnneeScolaire)),
        (typeof(RemunerationEnseignant), nameof(RemunerationEnseignant.AnneeScolaireId), typeof(AnneeScolaire)),
    ];

    private readonly DbContext _contexte;

    public ControleReferencesEtablissementEf(DbContext contexte) => _contexte = contexte;

    public async Task<string?> TrouverLienVersUneAutreEcoleAsync(EntiteBase entite, Guid etablissementId, CancellationToken ct)
    {
        foreach (var (colonne, typeLie) in Liens(entite.GetType()))
        {
            if (colonne.GetValue(entite) is not Guid idLie || idLie == Guid.Empty) continue;

            // Entités suivies d'abord (fiche créée plus tôt dans le même envoi), puis la base SANS filtre d'école (Travail 10c) :
            // filtrée, la fiche d'une autre école serait « introuvable » et le lien passerait.
            if (typeof(EntiteBase).IsAssignableFrom(typeLie) is false
                || await RegistreEntitesSynchronisablesEf.TrouverSansFiltreAsync(_contexte, typeLie, idLie, ct) is not { } lie) continue;

            // Établissement lié : son propre Id ; ligne système : null, commune à toutes les écoles.
            var ecoleDuLien = EntiteEtablissementHelper.ObtenirEtablissementId(lie);
            if (ecoleDuLien is not null && ecoleDuLien != etablissementId) return typeLie.Name;
        }

        return null;
    }

    private IEnumerable<(PropertyInfo Colonne, Type Cible)> Liens(Type typeEntite)
    {
        if (_contexte.Model.FindEntityType(typeEntite) is { } modele)
        {
            foreach (var cle in modele.GetForeignKeys())
            {
                if (cle.Properties is not [{ PropertyInfo: { } colonne }]) continue;
                if (cle.PrincipalKey.Properties is not [{ Name: nameof(EntiteBase.Id) }]) continue;
                if (!typeof(EntiteBase).IsAssignableFrom(cle.PrincipalEntityType.ClrType)) continue;
                yield return (colonne, cle.PrincipalEntityType.ClrType);
            }
        }

        foreach (var (porteur, nom, cible) in LiensSansCle)
        {
            if (porteur.IsAssignableFrom(typeEntite) && typeEntite.GetProperty(nom) is { } colonne) yield return (colonne, cible);
        }
    }
}
