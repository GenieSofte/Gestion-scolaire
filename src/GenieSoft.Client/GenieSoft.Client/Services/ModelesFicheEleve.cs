using System;
using System.Collections.Generic;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Services;

// Modèles de lecture de la Fiche Élève (RAPPORT.md §105-§106) : des données BRUTES (décimaux, dates, énumérations), lues par élève dans la base locale par
// IServiceFicheEleve. Aucune mise en forme ici : l'affichage (« 45 000 FCFA », « 3 sur 5 pièces fournies ») est calculé par PresentationFicheEleve,
// ce qui permet de tester chaque règle sans base ni écran.

/// <summary>Une ligne du parcours de l'élève : une inscription dans CET établissement, ou une scolarité antérieure (table HistoriqueScolaire).</summary>
/// <param name="Annee">Libellé de l'année scolaire (« 2026-2027 »).</param>
/// <param name="Classe">Nom de la classe (inscription) ou niveau de classe (scolarité antérieure).</param>
/// <param name="Etablissement">Nom de l'établissement pour une scolarité antérieure ; null pour une inscription dans cet établissement.</param>
/// <param name="TypeInscription">Nouvelle, réinscription ou transfert ; null pour une scolarité antérieure.</param>
/// <param name="EstEnCours">Vrai pour l'année dont les dates contiennent aujourd'hui.</param>
/// <param name="MoyenneGenerale">Moyenne et rang connus uniquement pour une scolarité antérieure.</param>
public sealed record LigneParcours(
    string Annee, string Classe, string? Etablissement, TypeInscription? TypeInscription, bool EstEnCours,
    decimal? MoyenneGenerale, int? Rang, string? Decision, DateTime TriDebut);

/// <summary>Scolarité de l'élève : classe de l'inscription la plus récente et parcours complet.</summary>
public sealed record ScolariteEleve(
    Guid? ClasseId, string? ClasseNom, string? AnneeLibelle, DateTime? DateInscription, IReadOnlyList<LigneParcours> Parcours);

/// <summary>Un tuteur lié à l'élève (« Tuteurs et contacts »).</summary>
public sealed record TuteurFiche(
    Guid TuteurId, string Prenom, string Nom, string? LienParente, bool ContactUrgence, bool EstPayeur,
    string TelephonePrincipal, string? TelephoneSecondaire, int? OrdrePriorite);

/// <summary>Un tuteur existant de l'établissement qu'on peut lier à l'élève (frère, sœur : pas de doublon à créer).</summary>
public sealed record TuteurLiable(Guid TuteurId, string Prenom, string Nom, string? LienParente, string TelephonePrincipal);

/// <summary>Une pièce à fournir (un type de document de l'établissement) et son état pour CET élève.</summary>
public sealed record DocumentFiche(Guid TypeDocumentId, string Nom, bool Obligatoire, bool Fourni, DateTime? FourniLe = null, string? FourniPar = null);

/// <summary>Un frais assigné à l'élève : un échéancier, avec le NOM du frais et sa période.</summary>
public sealed record EcheancierFiche(
    Guid Id, string Frais, string Periode, decimal MontantTotal, decimal Reduction, decimal Paye, decimal Solde, DateTime? Echeance,
    DateTime? DatePaiementRecent, Guid? RecuId)
{
    /// <summary>Travail 4 : un frais annulé ou exonéré reste visible, barré, et ne compte plus dans le dû.</summary>
    public EtatEcheancier Etat { get; init; }
    public string? MotifEtat { get; init; }
    public DateTime? EtatChangeLe { get; init; }
    public string? EtatChangePar { get; init; }
    public Guid TypeFraisId { get; init; }
    public decimal NetDu => Etat == EtatEcheancier.Actif ? MontantTotal - Reduction : 0m;
    public decimal Credit => Math.Max(0m, Paye - NetDu);
}

/// <summary>Un paiement de l'élève, rattaché à son frais et à son reçu.</summary>
public sealed record PaiementFiche(Guid Id, DateTime Date, decimal Montant, string Frais, string Mode, Guid? RecuId, bool RecuAnnule)
{
    // Travail 5c : la traçabilité du paiement, tirée des données déjà enregistrées.
    public string? NumeroRecu { get; init; }
    public DateTime DateSaisie { get; init; }
    public string? SaisiPar { get; init; }
    public string? Reference { get; init; }
    public string? FraisDetail { get; init; }
    /// <summary>Saisi sur ce poste et pas encore envoyé au serveur.</summary>
    public bool EnAttenteSynchronisation { get; init; }
    /// <summary>Saisi sur ce poste (le journal d'envoi le connaît) ; sinon reçu d'un autre poste.</summary>
    public bool SaisiSurCePoste { get; init; }
    public string? MotifAnnulation { get; init; }
    public DateTime? AnnuleLe { get; init; }
    /// <summary>Impressions du reçu, la plus ancienne d'abord.</summary>
    public IReadOnlyList<(DateTime Date, string? Par)> Impressions { get; init; } = [];
}

/// <summary>Situation financière complète de l'élève.</summary>
public sealed record FinancesEleve(IReadOnlyList<EcheancierFiche> Echeanciers, IReadOnlyList<PaiementFiche> Paiements)
{
    /// <summary>Déjà rendu à l'élève : retiré du crédit (Travail 1b).</summary>
    public decimal DejaRembourse { get; init; }

    /// <summary>La frise de l'onglet (Travail 4e) : facturations, paiements, annulations, remboursements.</summary>
    public IReadOnlyList<EvenementFinance> Historique { get; init; } = [];
}

/// <summary>Un événement de la frise financière de l'élève, tiré des données enregistrées.</summary>
public sealed record EvenementFinance(DateTime Date, string Texte, string? Auteur, decimal? Montant, string? Motif = null);

/// <summary>Une période de notation proposée dans les onglets Notes et Présences.</summary>
public sealed record PeriodeFiche(Guid Id, string Nom, DateTime Debut, DateTime Fin, bool EnCours);

/// <summary>Une matière d'un bulletin généré.</summary>
public sealed record LigneBulletinFiche(
    string Matiere, decimal? Coefficient, decimal? MoyenneEleve, decimal? MoyenneClasse, int? RangMatiere, string? Appreciation);

/// <summary>Le bulletin de la période pour l'élève (version la plus récente), avec sa synthèse.</summary>
public sealed record BulletinFiche(
    Guid BulletinId, StatutBulletin Statut, IReadOnlyList<LigneBulletinFiche> Lignes,
    decimal? MoyenneGenerale, decimal? MoyenneClasse, int? Rang, int? Effectif, string? Decision, string? Commentaire);

/// <summary>Une note saisie (affichée quand aucun bulletin n'a encore été généré pour la période).</summary>
public sealed record NoteSaisieFiche(string Matiere, string Evaluation, DateTime Date, decimal? Valeur, decimal? NoteMaximale, decimal? Coefficient, bool Absent);

/// <summary>Notes de l'élève pour une période : le bulletin s'il existe, sinon les notes saisies.</summary>
public sealed record NotesEleve(BulletinFiche? Bulletin, IReadOnlyList<NoteSaisieFiche> NotesSaisies);

/// <summary>Une absence ou un retard de l'élève.</summary>
public sealed record EvenementPresenceFiche(Guid Id, DateTime Date, StatutPresence Statut, string? Motif, StatutJustification? Justification);

/// <summary>Alerte d'absence (table AlerteAbsence) encore active pour l'élève.</summary>
public sealed record AlerteAbsenceFiche(TypeAlerte Type, int? SeuilAtteint, string? Message);

/// <summary>Présences de l'élève pour une période : comptes bruts et événements (absences, retards).</summary>
public sealed record PresencesEleve(
    int JoursEnregistres, int Presents, int Absents, int Retards, int AJustifier,
    IReadOnlyList<EvenementPresenceFiche> Evenements, IReadOnlyList<AlerteAbsenceFiche> AlertesActives);

/// <summary>Un changement de statut du dossier (table HistoriqueStatutEleve) : libellés lisibles, auteur nommé.</summary>
public sealed record ChangementStatutFiche(DateTime QuandUtc, string Ancien, string Nouveau, string? Auteur);

/// <summary>Statut courant du dossier et ses derniers changements.</summary>
public sealed record StatutDossier(
    Guid StatutId, string Libelle, bool EstActif, DateTime? DepuisUtc, IReadOnlyList<ChangementStatutFiche> Historique);

/// <summary>Faits qui alimentent les alertes mais qui ne sont pas déjà dans une autre section.</summary>
public sealed record SignauxEleve(int AbsencesAJustifier, IReadOnlyList<AlerteAbsenceFiche> AlertesAbsenceActives, bool InscriptionManquantePourAnneeEnCours);

/// <summary>Ce que l'archivage doit annoncer avant d'être confirmé (faits établis en base, jamais supposés).</summary>
public sealed record ResumeAvantArchivage(string? ClasseNom, decimal SoldeRestant);
