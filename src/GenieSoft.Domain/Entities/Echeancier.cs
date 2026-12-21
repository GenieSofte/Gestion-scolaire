using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Echeancier : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TypeFraisId { get; private set; }
    public Guid PeriodeFraisId { get; private set; }

    /// <summary>Année scolaire du frais (RAPPORT.md §153) : les doublons se contrôlent par année, pour que la rentrée suivante reparte de zéro.
    /// Obligatoire à la création ; null seulement pour une ligne ancienne que la migration n'a pas pu rattacher (école sans aucune année)
    /// ou poussée par un ancien poste avant que le serveur ne la complète.</summary>
    public Guid? AnneeScolaireId { get; private set; }
    public decimal MontantTotal { get; private set; }
    public DateTime? Echeance { get; private set; }
    public decimal MontantPaye { get; private set; }
    public decimal Solde { get; private set; }
    public StatutEcheancier Statut { get; private set; }

    /// <summary>Remise accordée sur ce frais (bourse, réduction familiale, etc.),
    /// 0 par défaut — jamais négative, jamais supérieure à <see cref="MontantTotal"/>.
    /// Ajoutée le 2026-10-07 (audit dédié) : jusqu'ici, une réduction ne pouvait se
    /// faire qu'en saisissant directement un <see cref="MontantTotal"/> plus bas,
    /// sans aucune trace de pourquoi. <see cref="Solde"/> se calcule désormais sur
    /// le montant NET (MontantTotal - MontantReduction), le montant brut restant
    /// affiché séparément pour la traçabilité.</summary>
    public decimal MontantReduction { get; private set; }

    /// <summary>Motif de la réduction — obligatoire si <see cref="MontantReduction"/>
    /// {'>'} 0, même rigueur que <see cref="Depense.MotifAnnulation"/>/<see cref="Recu.MotifAnnulation"/>.</summary>
    public string? MotifReduction { get; private set; }

    /// <summary>Pourcentage saisi pour la réduction, gardé pour l'affichage (Travail 1c). Le calcul se fait toujours sur
    /// <see cref="MontantReduction"/>, en FCFA entiers, pour qu'aucun arrondi ne dérive.</summary>
    public decimal? PourcentageReduction { get; private set; }

    /// <summary>État administratif (Travail 1b) : un frais annulé ou exonéré n'est plus dû ; ce qui avait été payé devient un crédit.</summary>
    public EtatEcheancier Etat { get; private set; }
    public string? MotifEtat { get; private set; }
    public DateTime? EtatChangeLe { get; private set; }
    public Guid? EtatChangePar { get; private set; }

    /// <summary>Ce que l'élève doit pour ce frais : le net de la réduction, ou rien s'il est annulé ou exonéré.</summary>
    public decimal NetDu => Etat == EtatEcheancier.Actif ? MontantTotal - MontantReduction : 0m;

    /// <summary>Ce qui a été payé au-delà du dû (réduction accordée après paiement, frais annulé déjà payé) : un crédit pour l'élève.</summary>
    public decimal Credit => Math.Max(0m, MontantPaye - NetDu);

    private Echeancier()
    {
    }

    public Echeancier(
        Guid etablissementId, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, Guid anneeScolaireId, decimal montantTotal, DateTime? echeance,
        decimal montantReduction = 0m, string? motifReduction = null, Guid? id = null)
    {
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (typeFraisId == Guid.Empty)
            throw new DomainException("Le type de frais est obligatoire.");
        if (periodeFraisId == Guid.Empty)
            throw new DomainException("La période de frais est obligatoire.");
        if (montantTotal <= 0)
            throw new DomainException("Le montant total doit être strictement positif.");
        if (montantTotal > 9_999_999_999m)
            throw new DomainException("Le montant total ne peut pas dépasser 9 999 999 999 FCFA.");
        Garde.FcfaEntier(montantTotal);
        Garde.FcfaEntier(montantReduction);
        if (montantReduction < 0)
            throw new DomainException("Le montant de la réduction ne peut pas être négatif.");
        if (montantReduction > montantTotal)
            throw new DomainException("Le montant de la réduction ne peut pas dépasser le montant total.");
        if (montantReduction > 0 && string.IsNullOrWhiteSpace(motifReduction))
            throw new DomainException("Le motif de la réduction est obligatoire.");
        Garde.Longueur(motifReduction, 250, "Le motif de la réduction");

        Id = id ?? IdentifiantPour(etablissementId, eleveId, typeFraisId, periodeFraisId, anneeScolaireId);
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TypeFraisId = typeFraisId;
        PeriodeFraisId = periodeFraisId;
        AnneeScolaireId = anneeScolaireId;
        MontantTotal = montantTotal;
        Echeance = echeance.HasValue ? DateTime.SpecifyKind(echeance.Value, DateTimeKind.Utc) : null;
        MontantPaye = 0m;
        MontantReduction = montantReduction;
        MotifReduction = montantReduction > 0 ? motifReduction!.Trim() : null;
        Solde = montantTotal - montantReduction;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Modifie les termes de l'échéancier (montant, échéance, réduction) — refusé dès
    /// qu'un paiement a été enregistré, même partiel, pour éviter de corriger en silence un
    /// document déjà engagé envers l'élève/sa famille. Au-delà de cette garde, revalide les mêmes
    /// règles que le constructeur et recalcule <see cref="Solde"/>/<see cref="Statut"/>.</summary>
    public void Modifier(decimal montantTotal, DateTime? echeance, decimal montantReduction, string? motifReduction, DateTime maintenant)
    {
        ExigerActif();
        if (MontantPaye > 0m)
            throw new DomainException("Cet échéancier a déjà reçu un paiement, il ne peut plus être modifié.");
        if (montantTotal <= 0)
            throw new DomainException("Le montant total doit être strictement positif.");
        if (montantTotal > 9_999_999_999m)
            throw new DomainException("Le montant total ne peut pas dépasser 9 999 999 999 FCFA.");
        Garde.FcfaEntier(montantTotal);
        Garde.FcfaEntier(montantReduction);
        if (montantReduction < 0)
            throw new DomainException("Le montant de la réduction ne peut pas être négatif.");
        if (montantReduction > montantTotal)
            throw new DomainException("Le montant de la réduction ne peut pas dépasser le montant total.");
        if (montantReduction > 0 && string.IsNullOrWhiteSpace(motifReduction))
            throw new DomainException("Le motif de la réduction est obligatoire.");
        Garde.Longueur(motifReduction, 250, "Le motif de la réduction");

        MontantTotal = montantTotal;
        Echeance = echeance.HasValue ? DateTime.SpecifyKind(echeance.Value, DateTimeKind.Utc) : null;
        if (montantReduction != MontantReduction) PourcentageReduction = null; // un pourcentage ne survit qu'à sa réduction
        MontantReduction = montantReduction;
        MotifReduction = montantReduction > 0 ? motifReduction!.Trim() : null;
        Solde = montantTotal - montantReduction;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }

    /// <summary>Anti-doublon par année (RAPPORT.md §89 et §152, rendues annuelles au §153) : un seul échéancier par élève × type × période ×
    /// année ; pour un type payé une seule fois par an (<paramref name="typeAnnuel"/>), un seul par élève × type × année, quelle que soit la
    /// période. Les échéanciers archivés et <paramref name="ignorerId"/> ne comptent pas. Renvoie le motif du refus, ou null.</summary>
    public static string? MotifDoublon(
        IEnumerable<Echeancier> existants, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, Guid? anneeScolaireId, bool typeAnnuel,
        Guid? ignorerId = null)
    {
        var memeAnnee = existants.Where(e => e.Id != ignorerId && !e.EstSupprime && e.EleveId == eleveId && e.TypeFraisId == typeFraisId
                                             && e.AnneeScolaireId == anneeScolaireId).ToList();
        if (memeAnnee.FirstOrDefault(e => e.Etat != EtatEcheancier.Actif && (typeAnnuel || e.PeriodeFraisId == periodeFraisId)) is { } horsService)
            return horsService.Etat == EtatEcheancier.Annule
                ? "Ce frais est annulé pour cet élève. Rétablissez-le plutôt que de l'appliquer à nouveau."
                : "Cet élève est exonéré de ce frais. Rétablissez-le plutôt que de l'appliquer à nouveau.";
        if (typeAnnuel && memeAnnee.Count > 0)
            return "Cet élève a déjà cet échéancier pour cette année scolaire, et ce frais se paie une seule fois par an. Modifiez-le plutôt que d'en créer un second.";
        if (memeAnnee.Any(e => e.PeriodeFraisId == periodeFraisId))
            return "Un échéancier existe déjà pour cet élève, ce type de frais et cette période sur cette année scolaire. Modifiez-le plutôt que d'en créer un second.";
        return null;
    }

    /// <summary>Identifiant tiré de la clé du frais (Finances, Travail 1a) : deux postes hors ligne qui appliquent le même frais au même
    /// élève fabriquent la MÊME ligne, que la synchronisation reconnaît, au lieu de deux dettes concurrentes. Un frais payé une fois
    /// par an (<paramref name="typeAnnuel"/>) ignore la période : deux postes qui choisissent deux périodes convergent aussi.</summary>
    public static Guid IdentifiantPour(Guid etablissementId, Guid eleveId, Guid typeFraisId, Guid periodeFraisId, Guid anneeScolaireId, bool typeAnnuel = false)
        => IdentifiantDeterministe.Pour(etablissementId, eleveId, typeFraisId, typeAnnuel ? Guid.Empty : periodeFraisId, anneeScolaireId);

    /// <summary>L'identifiant à donner à une nouvelle ligne : celui de sa clé, sauf si une ligne archivée le porte déjà (frais retiré puis
    /// réappliqué), auquel cas un identifiant neuf. shortcut: deux postes qui réappliquent hors ligne un frais archivé créent deux lignes,
    /// que le contrôle des doublons du serveur refuse ; à revoir avec le rétablissement (Travail 1b).</summary>
    public static Guid IdentifiantLibre(IEnumerable<Echeancier> existants, Guid etablissementId, Guid eleveId, Guid typeFraisId,
        Guid periodeFraisId, Guid anneeScolaireId, bool typeAnnuel)
    {
        var id = IdentifiantPour(etablissementId, eleveId, typeFraisId, periodeFraisId, anneeScolaireId, typeAnnuel);
        return existants.Any(e => e.Id == id) ? Guid.NewGuid() : id;
    }

    /// <summary>Les paiements valides sont la seule vérité (Travail 1a) : le serveur recalcule ici le payé et le solde à partir de leur
    /// somme. Additionner à chaque paiement faisait perdre un encaissement quand deux postes hors ligne écrivaient le même champ. Un
    /// trop-perçu laisse le solde à 0 et reste visible (payé supérieur au net) jusqu'au crédit du Travail 1b.</summary>
    /// <returns>true si le payé, le solde ou le statut a changé.</returns>
    public bool RecalculerPaiements(decimal totalPaiementsValides, DateTime maintenant)
    {
        if (totalPaiementsValides < 0)
            throw new DomainException("Le total des paiements ne peut pas être négatif.");
        var solde = Math.Max(0m, NetDu - totalPaiementsValides);
        var statut = solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        if (MontantPaye == totalPaiementsValides && Solde == solde && Statut == statut) return false;
        MontantPaye = totalPaiementsValides;
        Solde = solde;
        Statut = statut;
        MarquerModifie(maintenant);
        return true;
    }

    /// <summary>Réduction accordée à part (Travail 1c), même après un paiement : une bourse se décide souvent en cours d'année. Si elle
    /// dépasse le reste à payer, l'excédent devient un crédit (<see cref="Credit"/>). 0 retire la réduction.</summary>
    public void AccorderReduction(decimal montant, decimal? pourcentage, string? motif, DateTime maintenant)
    {
        ExigerActif();
        if (montant < 0)
            throw new DomainException("Le montant de la réduction ne peut pas être négatif.");
        Garde.FcfaEntier(montant);
        if (montant > MontantTotal)
            throw new DomainException($"La réduction ({Fcfa(montant)}) dépasse le montant du frais ({Fcfa(MontantTotal)}).");
        if (montant > 0 && string.IsNullOrWhiteSpace(motif))
            throw new DomainException("Indiquez le motif de la réduction : il restera au journal.");
        Garde.Longueur(motif, 250, "Le motif de la réduction");

        MontantReduction = montant;
        MotifReduction = montant > 0 ? motif!.Trim() : null;
        PourcentageReduction = montant > 0 ? pourcentage : null;
        RecalculerSolde();
        MarquerModifie(maintenant);
    }

    /// <summary>Convertit un pourcentage en FCFA entiers, arrondis au plus proche (Travail 1c).</summary>
    public static decimal ReductionDepuisPourcentage(decimal montantTotal, decimal pourcentage)
    {
        if (pourcentage <= 0 || pourcentage > 100)
            throw new DomainException("Le pourcentage de réduction doit être compris entre 1 et 100.");
        return Math.Round(montantTotal * pourcentage / 100m, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Annule le frais (Travail 1b) : il n'est plus dû, ce qui avait été payé devient un crédit. Rien n'est supprimé.</summary>
    public void Annuler(string? motif, Guid? auteur, DateTime maintenant) => ChangerEtat(EtatEcheancier.Annule, motif, auteur, maintenant);

    /// <summary>Exonère l'élève de ce frais (Travail 1b) : même effet qu'une annulation, motif différent dans l'historique.</summary>
    public void Exonerer(string? motif, Guid? auteur, DateTime maintenant) => ChangerEtat(EtatEcheancier.Exonere, motif, auteur, maintenant);

    /// <summary>Rétablit un frais annulé ou exonéré (Travail 1b), au lieu d'en appliquer un second.</summary>
    public void Retablir(string? motif, Guid? auteur, DateTime maintenant)
    {
        if (Etat == EtatEcheancier.Actif)
            throw new DomainException("Ce frais est déjà actif.");
        ChangerEtat(EtatEcheancier.Actif, motif, auteur, maintenant);
    }

    private void ChangerEtat(EtatEcheancier etat, string? motif, Guid? auteur, DateTime maintenant)
    {
        if (etat != EtatEcheancier.Actif) ExigerActif();
        if (string.IsNullOrWhiteSpace(motif))
            throw new DomainException("Indiquez le motif : il restera au journal.");
        Garde.Longueur(motif, 250, "Le motif");
        Etat = etat;
        MotifEtat = motif.Trim();
        EtatChangeLe = maintenant;
        EtatChangePar = auteur;
        RecalculerSolde();
        MarquerModifie(maintenant);
    }

    /// <summary>Le serveur pose lui-même la date et l'auteur d'un changement d'état poussé : jamais lus dans la charge utile.</summary>
    public void TracerEtat(Guid? auteur, DateTime maintenant)
    {
        EtatChangeLe = maintenant;
        EtatChangePar = auteur;
    }

    private void RecalculerSolde()
    {
        Solde = Math.Max(0m, NetDu - MontantPaye);
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
    }

    private void ExigerActif()
    {
        if (Etat == EtatEcheancier.Annule)
            throw new DomainException("Ce frais est annulé. Rétablissez-le avant de le modifier.");
        if (Etat == EtatEcheancier.Exonere)
            throw new DomainException("L'élève est exonéré de ce frais. Rétablissez-le avant de le modifier.");
    }

    public static string Fcfa(decimal montant) =>
        montant.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")).Replace('\u202F', ' ').Replace('\u00A0', ' ') + " FCFA";

    /// <summary>Règles revérifiées par le serveur sur une ligne poussée (Travail 1b) : un poste modifié ne force ni une réduction de
    /// 200 %, ni des centimes, ni une annulation sans motif.</summary>
    /// Les centimes ne sont revérifiés qu'au changement du montant (handler) : une ancienne ligne avec centimes reste modifiable.
    public static void VerifierRegles(Echeancier e)
    {
        if (e.MontantReduction < 0 || e.MontantReduction > e.MontantTotal)
            throw new DomainException($"La réduction ({Fcfa(e.MontantReduction)}) dépasse le montant du frais ({Fcfa(e.MontantTotal)}).");
        if (e.MontantReduction > 0 && string.IsNullOrWhiteSpace(e.MotifReduction))
            throw new DomainException("Indiquez le motif de la réduction : il restera au journal.");
        if (e.PourcentageReduction is <= 0 or > 100)
            throw new DomainException("Le pourcentage de réduction doit être compris entre 1 et 100.");
        if (e.Etat != EtatEcheancier.Actif && string.IsNullOrWhiteSpace(e.MotifEtat))
            throw new DomainException("Indiquez le motif : il restera au journal.");
    }

    /// <summary>Donne au frais la date limite fixée après sa facturation, s'il n'en avait aucune (sans date, il ne peut jamais passer en retard).
    /// Une date déjà posée n'est jamais remplacée ; un paiement reçu n'empêche pas de la poser.</summary>
    public void FixerEcheanceSiAbsente(DateTime dateLimite, DateTime maintenant)
    {
        if (Echeance.HasValue || EstSupprime) return;
        Echeance = DateTime.SpecifyKind(dateLimite.Date, DateTimeKind.Utc);
        MarquerModifie(maintenant);
    }

    public void AppliquerPaiement(decimal montant, DateTime maintenant)
    {
        ExigerActif();
        if (montant <= 0)
            throw new DomainException("Le montant du paiement doit être strictement positif.");
        if (montant > Solde)
            throw new DomainException("Le montant du paiement dépasse le solde restant de l'échéancier.");

        MontantPaye += montant;
        Solde -= montant;
        Statut = Solde == 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }

    public void RetirerPaiement(decimal montant, DateTime maintenant)
    {
        if (montant <= 0)
            throw new DomainException("Le montant à retirer doit être strictement positif.");

        MontantPaye -= montant;
        if (MontantPaye < 0m)
            MontantPaye = 0m;
        Solde = MontantTotal - MontantReduction - MontantPaye;
        Statut = Solde <= 0m ? StatutEcheancier.Solde : StatutEcheancier.Actif;
        MarquerModifie(maintenant);
    }
}
