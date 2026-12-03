using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.ViewModels.Eleves;

// Modèles d'AFFICHAGE de la Fiche Élève (RAPPORT.md §106) : tout est déjà mis en forme (« 45 000 », « 14,5 », « 3 sur 5 pièces fournies »). Les écrans ne font aucun calcul.

/// <summary>Index des onglets de la fiche (cibles des liens des alertes).</summary>
public static class OngletsFiche
{
    public const int VueEnsemble = 0;
    public const int Notes = 1;
    public const int Presences = 2;
    public const int Finances = 3;
    public const int Documents = 4;
}

/// <summary>Un tuteur lié à l'élève (« Tuteurs et contacts »).</summary>
public sealed record TuteurEleveLigne(
    string Nom, string Initiales, string? LienParente, bool ContactUrgence, string TelephonePrincipal, string? TelephoneSecondaire, bool EstPayeur = false)
{
    public bool AUnLien => !string.IsNullOrWhiteSpace(LienParente);
    public bool ATelephoneSecondaire => !string.IsNullOrWhiteSpace(TelephoneSecondaire);
}

/// <summary>Une pièce à fournir (type de document de l'établissement) et son état pour cet élève.
/// <see cref="ReceptionLe"/> et <see cref="ReceptionPar"/> : « 12/09/2026 » et « Aïcha Moussa » quand la pièce est fournie, « — » sinon.</summary>
public sealed record PieceFicheLigne(Guid TypeDocumentId, string Nom, bool Obligatoire, bool Fourni, string ReceptionLe = "—", string ReceptionPar = "—")
{
    public bool EstManquante => Obligatoire && !Fourni;
    public bool EstNonFournieFacultative => !Obligatoire && !Fourni;
    public string Libelle => Fourni ? "Fournie" : Obligatoire ? "Manquante" : "Facultative";
    public string Detail => Obligatoire ? "Obligatoire" : "Facultative";
}

/// <summary>Liste de contrôle des pièces et son résumé (« 3 sur 5 pièces fournies »). <see cref="Progression"/> : 0 à 100.</summary>
public sealed record PiecesAffichage(IReadOnlyList<PieceFicheLigne> Pieces, string Resume, int Manquantes)
{
    public bool AManquantes => Manquantes > 0;
    public int Fournies => Pieces.Count(p => p.Fourni);
    public double Progression => Pieces.Count == 0 ? 0 : 100.0 * Fournies / Pieces.Count;
    public string Compteur => $"{Fournies} / {Pieces.Count}";
    public string Alerte => Manquantes == 1 ? "1 pièce obligatoire manque au dossier." : $"{Manquantes} pièces obligatoires manquent au dossier.";
}

/// <summary>Une ligne du parcours de scolarité. <see cref="EstDernier"/> sert à ne pas tracer de trait sous la dernière.</summary>
public sealed record ParcoursLigne(string Titre, string Detail, bool EstActuelle, bool EstDernier);

/// <summary>Une alerte calculée, avec le lien vers l'onglet où la traiter (null : rien à ouvrir).</summary>
public sealed record AlerteFiche(string Gravite, string Titre, string Detail, int? OngletCible)
{
    public bool EstDanger => Gravite == "danger";
    public bool EstAvertissement => Gravite == "warn";
    public bool EstInfo => Gravite == "info";
    public bool ALien => OngletCible is not null;
}

/// <summary>Un frais assigné, avec son nom (« Scolarité », « Cantine ») et son état.</summary>
public sealed record LigneFraisFiche(
    string Frais, string Periode, string Montant, string Paye, string Solde, string Echeance, string StatutLibelle,
    bool EstRegle, bool EstPartiel, bool EstEnRetard, bool EstAVenir, Guid? RecuId)
{
    public bool AvecRecu => RecuId is not null;

    /// <summary>Plus de 30 jours de retard (Finances, Travail 2, §3.4) ; <see cref="EstEnRetard"/> est alors faux.</summary>
    public bool EstImpaye { get; init; }

    /// <summary>Travail 4b : annulé ou exonéré, affiché barré en bas avec <see cref="DetailEtat"/> (date, auteur, motif).</summary>
    public bool EstAnnule { get; init; }
    public string? DetailEtat { get; init; }
    public Guid EcheancierId { get; init; }
    public string Reduction { get; init; } = "";
    public bool AReduction => Reduction.Length > 0;
    public bool EstActif => !EstAnnule;
}

/// <summary>Un paiement de l'historique.</summary>
public sealed record LignePaiementFiche(string Date, string Montant, string Frais, string Mode, Guid? RecuId, bool RecuAnnule)
{
    public bool AvecRecu => RecuId is not null && !RecuAnnule;
}

/// <summary>Situation financière mise en forme : en-tête, échéancier, historique des paiements.</summary>
public sealed record FinancesAffichage(
    string MontantDu, string MontantPaye, string MontantSolde, double Pourcentage, string TexteResume,
    string StatutLibelle, bool EstAJour, bool EstEnRetard, bool EstImpaye,
    string ProchaineMontant, string ProchaineSuffixe, IReadOnlyList<LigneFraisFiche> Lignes, IReadOnlyList<LignePaiementFiche> Paiements)
{
    public bool AProchaineEcheance => !string.IsNullOrEmpty(ProchaineMontant);
    public bool ADesPaiements => Paiements.Count > 0;

    /// <summary>Tuile Crédit (Travail 4b) : payé en trop, moins le déjà remboursé ; affichée seulement si &gt; 0.</summary>
    public string MontantCredit { get; init; } = "0";
    public bool ACredit { get; init; }
    public decimal Credit { get; init; }
    /// <summary>« 2 frais en retard, dont 1 impayé depuis plus de 30 jours. » ; vide sans retard.</summary>
    public string Alerte { get; init; } = "";
    public bool AAlerte => Alerte.Length > 0;

    /// <summary>Travail 4d : bandeau des obligatoires manquants (rare grâce au rattrapage) et facultatifs que l'élève peut prendre.</summary>
    public string AAppliquer { get; init; } = "";
    public bool AObligatoiresManquants => AAppliquer.Length > 0;
    public IReadOnlyList<FraisDisponibleLigne> Disponibles { get; init; } = [];
    public bool ADisponibles => Disponibles.Count > 0;

    public IReadOnlyList<LigneHistoriqueFinance> Historique { get; init; } = [];
    public bool AHistorique => Historique.Count > 0;
}

public sealed record FraisDisponibleLigne(Guid TypeFraisId, string Nom, string Montant);

/// <summary>Une entrée de la frise financière (Travail 4e).</summary>
public sealed record LigneHistoriqueFinance(string Date, string Texte, string Detail, string Montant)
{
    public bool ADetail => Detail.Length > 0;
}

/// <summary>Une matière du bulletin.</summary>
public sealed record LigneNoteFiche(string Matiere, string Coefficient, string Moyenne, string MoyenneClasse, string Rang, string Appreciation);

/// <summary>Une note saisie (affichée tant qu'aucun bulletin n'est généré).</summary>
public sealed record LigneNoteSaisieFiche(string Matiere, string Evaluation, string Date, string Note, string Coefficient);

/// <summary>Notes de la période mises en forme : bulletin s'il existe, sinon notes saisies.</summary>
public sealed record NotesAffichage(
    bool ABulletin, IReadOnlyList<LigneNoteFiche> Lignes, IReadOnlyList<LigneNoteSaisieFiche> NotesSaisies,
    string MoyenneGenerale, string MoyenneClasse, string Rang, string? Mention, string? Decision, string? Commentaire, Guid? BulletinId, bool BulletinPublie)
{
    public bool APasDeBulletin => !ABulletin;
    public bool AUneMention => !string.IsNullOrEmpty(Mention);
    public bool AUneDecision => !string.IsNullOrWhiteSpace(Decision);
    public bool AUnCommentaire => !string.IsNullOrWhiteSpace(Commentaire);
}

/// <summary>Une absence ou un retard, avec ce qu'on peut en faire.</summary>
public sealed record EvenementPresenceLigne(
    Guid Id, string Date, string TypeLibelle, string Motif, string JustificationLibelle, bool EstAbsence, bool PeutEtreJustifie)
{
    public bool EstRetard => !EstAbsence;
}

/// <summary>Assiduité de la période mise en forme.</summary>
public sealed record PresencesAffichage(
    string Taux, double TauxValeur, string Resume, string BadgeLibelle, bool BadgeSucces, bool BadgeAvertissement, bool BadgeDanger,
    IReadOnlyList<EvenementPresenceLigne> Evenements)
{
    public bool AUnTaux => Taux != "—";
    public bool ADesEvenements => Evenements.Count > 0;
}

/// <summary>Une période proposée dans le sélecteur des onglets Notes et Présences.</summary>
public sealed record PeriodeOption(Guid Id, string Nom, DateTime Debut, DateTime Fin, bool EnCours)
{
    public override string ToString() => EnCours ? $"{Nom} (en cours)" : Nom;
}

/// <summary>Dernier changement et historique récent du statut du dossier, mis en forme.</summary>
public sealed record ChangementStatutLigne(string Date, string Texte);

/// <summary>Carte « Statut du dossier » mise en forme.</summary>
public sealed record StatutAffichage(string Libelle, bool EstActif, string Depuis, IReadOnlyList<ChangementStatutLigne> Historique)
{
    public bool AUnHistorique => Historique.Count > 0;
}

/// <summary>Faits clés du volet de consultation de la liste (RAPPORT.md §106) : mis en forme, lus pour la seule ligne consultée.</summary>
public sealed record ApercuVolet(
    string Classe, string Age, string Tuteur, string? TuteurTelephone, string StatutFinancier, bool FinancesAJour, bool FinancesEnRetard, bool FinancesImpaye)
{
    public bool ATelephone => !string.IsNullOrWhiteSpace(TuteurTelephone);
    public bool FinancesNeutres => !FinancesAJour && !FinancesEnRetard && !FinancesImpaye;
}

/// <summary>Règles d'affichage et de calcul de la Fiche Élève, SANS base ni écran : chaque règle se teste seule.</summary>
public static class PresentationFicheEleve
{
    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    // ---------- Formats ----------

    /// <summary>Espace normal (U+0020) comme séparateur de milliers : même convention que PaiementLigne, FinancesViewModel et RecuViewModel.</summary>
    public static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");

    public static string DateLongue(DateTime date) => date.ToString("d MMMM yyyy", Fr);

    public static string DateCourte(DateTime date) => date.ToString("dd/MM/yyyy", Fr);

    /// <summary>« 14 », « 14,5 », « 13,75 » : deux décimales au plus, sans zéros inutiles.</summary>
    public static string Nombre(decimal valeur) => valeur.ToString("0.##", Fr);

    public static string Initiales(string prenom, string nom)
    {
        var premiere = prenom.Length > 0 ? char.ToUpperInvariant(prenom[0]) : '?';
        var seconde = nom.Length > 0 ? char.ToUpperInvariant(nom[0]) : '?';
        return $"{premiere}{seconde}";
    }

    /// <summary>Âge en années révolues ; null si la date est inconnue ou dans le futur.</summary>
    public static int? Age(DateTime naissance, DateTime aujourdHui)
    {
        if (naissance == default || naissance.Date > aujourdHui.Date)
        {
            return null;
        }

        var age = aujourdHui.Year - naissance.Year;
        if (naissance.Date > aujourdHui.Date.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    /// <summary>« 09/04/2012 (14 ans) » ; « — » si inconnue.</summary>
    public static string DateNaissanceAvecAge(DateTime naissance, DateTime aujourdHui)
    {
        if (naissance == default)
        {
            return "—";
        }

        var age = Age(naissance, aujourdHui);
        return age is { } a ? $"{DateCourte(naissance)} ({a} an{(a > 1 ? "s" : string.Empty)})" : DateCourte(naissance);
    }

    private static string Pluriel(int n, string singulier, string pluriel) => n > 1 ? pluriel : singulier;

    // ---------- Tuteurs ----------

    public static TuteurEleveLigne Tuteur(TuteurFiche t) =>
        new($"{t.Prenom} {t.Nom}", Initiales(t.Prenom, t.Nom), t.LienParente, t.ContactUrgence, t.TelephonePrincipal, t.TelephoneSecondaire, t.EstPayeur);

    // ---------- Pièces ----------

    public static PiecesAffichage Pieces(IReadOnlyList<DocumentFiche> documents)
    {
        var lignes = documents.Select(d => new PieceFicheLigne(
            d.TypeDocumentId, d.Nom, d.Obligatoire, d.Fourni,
            d.Fourni && d.FourniLe is { } le ? le.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "—",
            d.Fourni && !string.IsNullOrWhiteSpace(d.FourniPar) ? d.FourniPar! : "—")).ToList();
        var fournies = lignes.Count(l => l.Fourni);
        var manquantes = lignes.Count(l => l.EstManquante);
        var resume = lignes.Count == 0
            ? "Aucun type de document n'est configuré."
            : $"{fournies} sur {lignes.Count} {Pluriel(lignes.Count, "pièce fournie", "pièces fournies")}"
              + (manquantes > 0 ? $" · {manquantes} obligatoire{(manquantes > 1 ? "s" : string.Empty)} manquante{(manquantes > 1 ? "s" : string.Empty)}" : string.Empty);
        return new PiecesAffichage(lignes, resume, manquantes);
    }

    // ---------- Parcours ----------

    private static string LibelleInscription(TypeInscription type) => type switch
    {
        TypeInscription.Reinscription => "Réinscription",
        TypeInscription.Transfert => "Transfert",
        _ => "Première inscription",
    };

    public static IReadOnlyList<ParcoursLigne> Parcours(IReadOnlyList<LigneParcours> lignes)
    {
        var ordonnees = lignes.OrderByDescending(l => l.TriDebut).ToList();
        var resultat = new List<ParcoursLigne>(ordonnees.Count);
        for (var i = 0; i < ordonnees.Count; i++)
        {
            var l = ordonnees[i];
            string detail;
            if (l.Etablissement is null)
            {
                var type = l.TypeInscription is { } t ? LibelleInscription(t) : "Inscription";
                detail = l.EstEnCours ? $"Année en cours · {type}" : type;
            }
            else
            {
                var morceaux = new List<string> { l.Etablissement };
                if (l.MoyenneGenerale is { } moyenne) morceaux.Add($"moyenne {Nombre(moyenne)}/20");
                if (l.Rang is { } rang) morceaux.Add($"rang {rang}");
                if (!string.IsNullOrWhiteSpace(l.Decision)) morceaux.Add(l.Decision!);
                detail = string.Join(" · ", morceaux);
            }

            resultat.Add(new ParcoursLigne($"{l.Annee} · {l.Classe}", detail, l.EstEnCours, i == ordonnees.Count - 1));
        }

        return resultat;
    }

    // ---------- Finances ----------

    private static bool EstEnRetard(EcheancierFiche e, DateTime aujourdHui) => e.Solde > 0 && e.Echeance is { } d && d.Date < aujourdHui.Date;

    public static FinancesAffichage Finances(FinancesEleve finances, DateTime aujourdHui)
    {
        var tous = finances.Echeanciers;
        var echeanciers = tous.Where(e => e.Etat == EtatEcheancier.Actif).ToList();
        // Travail 4a : le même calcul que la liste des paiements, le tableau de bord et le serveur.
        var (totalDu, totalPaye, solde) = SituationPaiement.Totaux(tous.Select(e => (e.NetDu, e.Paye)));
        var credit = Math.Max(0m, tous.Sum(e => e.Credit) - finances.DejaRembourse);
        var reglees = echeanciers.Count(e => e.Solde <= 0);

        var prochaine = echeanciers.Where(e => e.Solde > 0 && e.Echeance.HasValue).OrderBy(e => e.Echeance).FirstOrDefault();
        var statut = StatutFinancierEleve.Calculer(solde, totalPaye, prochaine?.Echeance, aujourdHui);
        var libelle = statut switch
        {
            StatutPaiementCalcule.EnRetard => "En retard",
            StatutPaiementCalcule.Impaye => "Impayé",
            _ => "À jour",
        };

        var lignes = echeanciers
            .OrderBy(e => e.Echeance.HasValue ? 0 : 1).ThenBy(e => e.Echeance)
            .Select(e =>
            {
                var regle = e.Solde <= 0;
                var impaye = SituationPaiement.EstImpaye(e.Solde, e.Echeance, aujourdHui);
                var retard = EstEnRetard(e, aujourdHui) && !impaye;
                var partiel = !regle && !retard && !impaye && e.Paye > 0;
                var avenir = !regle && !retard && !impaye && !partiel;
                var statutLigne = regle ? "Réglé" : impaye ? "Impayé" : retard ? "En retard" : partiel ? "Partiel" : "À venir";
                var echeance = regle
                    ? (e.DatePaiementRecent is { } p ? $"Réglé le {DateLongue(p)}" : "Réglé")
                    : e.Echeance is { } d ? DateLongue(d) : "Non définie";
                return new LigneFraisFiche(
                    e.Frais, e.Periode, $"{FormaterFcfa(e.NetDu)} FCFA", $"{FormaterFcfa(e.Paye)} FCFA", $"{FormaterFcfa(Math.Max(0m, e.Solde))} FCFA",
                    echeance, statutLigne, regle, partiel, retard, avenir, regle || e.Paye > 0 ? e.RecuId : null)
                {
                    EstImpaye = impaye, EcheancierId = e.Id, Reduction = e.Reduction > 0 ? $"− {FormaterFcfa(e.Reduction)} FCFA" : "",
                };
            })
            .Concat(tous.Where(e => e.Etat != EtatEcheancier.Actif).OrderBy(e => e.EtatChangeLe).Select(e =>
            {
                var etat = e.Etat == EtatEcheancier.Exonere ? "Exonéré" : "Annulé";
                var quand = e.EtatChangeLe is { } le ? $" le {DateLongue(le)}" : "";
                var qui = string.IsNullOrWhiteSpace(e.EtatChangePar) ? "" : $" par {e.EtatChangePar}";
                return new LigneFraisFiche(
                    e.Frais, e.Periode, $"{FormaterFcfa(e.MontantTotal - e.Reduction)} FCFA", $"{FormaterFcfa(e.Paye)} FCFA", "0 FCFA",
                    "—", etat, false, false, false, false, e.Paye > 0 ? e.RecuId : null)
                {
                    EstAnnule = true, EcheancierId = e.Id, DetailEtat = $"{etat}{quand}{qui} : {e.MotifEtat}",
                };
            }))
            .ToList();

        var paiements = finances.Paiements
            .Select(p => new LignePaiementFiche(DateLongue(p.Date), $"{FormaterFcfa(p.Montant)} FCFA", p.Frais, p.Mode, p.RecuId, p.RecuAnnule))
            .ToList();

        var texteResume = echeanciers.Count == 0
            ? string.Empty
            : $"{FormaterFcfa(totalPaye)} FCFA réglés sur {FormaterFcfa(totalDu)} FCFA · {reglees} {Pluriel(reglees, "frais réglé", "frais réglés")} sur {echeanciers.Count}";

        var enRetard = echeanciers.Count(e => SituationPaiement.EstEnRetard(e.Solde, e.Echeance, aujourdHui));
        var impayes = echeanciers.Count(e => SituationPaiement.EstImpaye(e.Solde, e.Echeance, aujourdHui));
        var alerte = enRetard == 0
            ? ""
            : $"{enRetard} frais en retard" + (impayes > 0 ? $", dont {impayes} {Pluriel(impayes, "impayé", "impayés")} depuis plus de 30 jours." : ".");

        return new FinancesAffichage(
            FormaterFcfa(totalDu), FormaterFcfa(totalPaye), FormaterFcfa(solde),
            totalDu > 0 ? (double)Math.Clamp(totalPaye / totalDu * 100m, 0m, 100m) : 0d,
            texteResume, libelle, statut == StatutPaiementCalcule.AJour, statut == StatutPaiementCalcule.EnRetard, statut == StatutPaiementCalcule.Impaye,
            prochaine is null ? string.Empty : $"{FormaterFcfa(prochaine.Solde)} FCFA",
            prochaine?.Echeance is { } date ? $" — {DateLongue(date)}" : string.Empty,
            lignes, paiements)
        {
            MontantCredit = FormaterFcfa(credit), ACredit = credit > 0, Credit = credit, Alerte = alerte,
            Historique = finances.Historique.Select(h => new LigneHistoriqueFinance(
                DateLongue(h.Date), h.Texte,
                string.Join(" · ", new[] { h.Auteur is null ? null : $"par {h.Auteur}", h.Motif is null ? null : $"motif : {h.Motif}" }.Where(x => x is not null)),
                h.Montant is { } m ? $"{(m < 0 ? "− " : "")}{FormaterFcfa(Math.Abs(m))} FCFA" : "")).ToList(),
        };
    }

    // ---------- Notes ----------

    private static string NoteSaisie(NoteSaisieFiche n)
    {
        if (n.Absent) return "Absent";
        if (n.Valeur is not { } valeur) return "—";
        return n.NoteMaximale is { } max && max != 20m ? $"{Nombre(valeur)} / {Nombre(max)}" : Nombre(valeur);
    }

    public static NotesAffichage Notes(NotesEleve notes)
    {
        var saisies = notes.NotesSaisies
            .Select(n => new LigneNoteSaisieFiche(n.Matiere, n.Evaluation, DateCourte(n.Date), NoteSaisie(n), n.Coefficient is { } c ? Nombre(c) : "—"))
            .ToList();

        if (notes.Bulletin is not { } b)
        {
            return new NotesAffichage(false, [], saisies, "—", "—", "—", null, null, null, null, false);
        }

        var lignes = b.Lignes
            .Select(l => new LigneNoteFiche(
                l.Matiere, l.Coefficient is { } c ? Nombre(c) : "—", l.MoyenneEleve is { } m ? Nombre(m) : "—",
                l.MoyenneClasse is { } mc ? Nombre(mc) : "—", l.RangMatiere is { } r ? $"{r}e" : "—",
                string.IsNullOrWhiteSpace(l.Appreciation) ? "—" : l.Appreciation!))
            .ToList();

        return new NotesAffichage(
            true, lignes, [],
            b.MoyenneGenerale is { } mg ? $"{Nombre(mg)} / 20" : "—",
            b.MoyenneClasse is { } mcl ? $"{Nombre(mcl)} / 20" : "—",
            b.Rang is { } rang && b.Effectif is { } effectif ? $"{rang}e / {effectif}" : "—",
            b.MoyenneGenerale is { } moy ? MentionsBulletin.Calculer(moy) : null,
            b.Decision, b.Commentaire, b.BulletinId, b.Statut == StatutBulletin.Publie);
    }

    // ---------- Présences ----------

    public static PresencesAffichage Presences(PresencesEleve p)
    {
        // Même définition que l'écran Présences : un retard n'est PAS une présence.
        var taux = p.JoursEnregistres > 0 ? p.Presents * 100.0 / p.JoursEnregistres : 0.0;
        var tauxTexte = p.JoursEnregistres > 0 ? $"{Math.Round(taux, MidpointRounding.AwayFromZero).ToString("0", Fr)} %" : "—";

        string resume;
        if (p.JoursEnregistres == 0)
        {
            resume = "Aucune présence enregistrée pour cette période.";
        }
        else
        {
            resume = $"{p.Presents} {Pluriel(p.Presents, "présence", "présences")} sur {p.JoursEnregistres} {Pluriel(p.JoursEnregistres, "jour enregistré", "jours enregistrés")}"
                + $" · {p.Absents} {Pluriel(p.Absents, "absence", "absences")} · {p.Retards} {Pluriel(p.Retards, "retard", "retards")}"
                + (p.AJustifier > 0 ? $" · {p.AJustifier} à justifier" : string.Empty);
        }

        // Aucun seuil inventé : le badge ne dit que ce que les données disent.
        string badge;
        bool succes = false, avertissement = false, danger = false;
        if (p.AlertesActives.Count > 0)
        {
            badge = "Alerte d'absence";
            danger = true;
        }
        else if (p.AJustifier > 0)
        {
            badge = "À justifier";
            avertissement = true;
        }
        else if (p.JoursEnregistres == 0)
        {
            badge = "Aucune donnée";
        }
        else
        {
            badge = "Aucune alerte";
            succes = true;
        }

        var evenements = p.Evenements.Select(e =>
        {
            var absence = e.Statut == StatutPresence.Absent;
            var justification = e.Justification switch
            {
                StatutJustification.EnAttente => "En attente de justification",
                StatutJustification.Justifiee => "Justifiée",
                StatutJustification.NonJustifiee => "Non justifiée",
                _ => "—",
            };
            return new EvenementPresenceLigne(
                e.Id, DateLongue(e.Date), absence ? "Absence" : "Retard", string.IsNullOrWhiteSpace(e.Motif) ? "Motif non précisé" : e.Motif!,
                justification, absence, e.Justification == StatutJustification.EnAttente);
        }).ToList();

        return new PresencesAffichage(tauxTexte, taux, resume, badge, succes, avertissement, danger, evenements);
    }

    // ---------- Statut du dossier ----------

    public static StatutAffichage Statut(StatutDossier statut)
    {
        var historique = statut.Historique
            .Select(c => new ChangementStatutLigne(
                DateCourte(c.QuandUtc.ToLocalTime()),
                $"{c.Ancien} → {c.Nouveau}" + (string.IsNullOrWhiteSpace(c.Auteur) ? string.Empty : $" · par {c.Auteur}")))
            .ToList();
        var depuis = statut.DepuisUtc is { } d ? $"Depuis le {DateLongue(d.ToLocalTime())}" : "Aucun changement de statut enregistré";
        return new StatutAffichage(statut.Libelle, statut.EstActif, depuis, historique);
    }

    // ---------- Alertes ----------

    private const int NombreMaxAlertesRetard = 3;

    /// <summary>Alertes calculées à partir des sections déjà chargées. Une section en échec (null) ne produit aucune alerte : on ne devine pas. Chaque alerte dit quoi faire et où.</summary>
    public static IReadOnlyList<AlerteFiche> Alertes(
        FinancesEleve? finances, IReadOnlyList<DocumentFiche>? documents, IReadOnlyList<TuteurFiche>? tuteurs, SignauxEleve? signaux, bool dossierActif, DateTime aujourdHui)
    {
        var alertes = new List<AlerteFiche>();

        if (finances is not null)
        {
            var retards = finances.Echeanciers.Where(e => EstEnRetard(e, aujourdHui)).OrderBy(e => e.Echeance).ToList();
            foreach (var e in retards.Take(NombreMaxAlertesRetard))
            {
                var jours = (aujourdHui.Date - e.Echeance!.Value.Date).Days;
                alertes.Add(new AlerteFiche(
                    "danger", $"Paiement en retard : {e.Frais}",
                    $"{FormaterFcfa(e.Solde)} FCFA dus depuis le {DateLongue(e.Echeance.Value)} ({jours} {Pluriel(jours, "jour", "jours")}).", OngletsFiche.Finances));
            }

            if (retards.Count > NombreMaxAlertesRetard)
            {
                var autres = retards.Count - NombreMaxAlertesRetard;
                alertes.Add(new AlerteFiche("danger", $"{autres} {Pluriel(autres, "autre frais en retard", "autres frais en retard")}", "Ouvrez l'onglet Finances pour le détail.", OngletsFiche.Finances));
            }
        }

        if (signaux is not null)
        {
            foreach (var a in signaux.AlertesAbsenceActives)
            {
                var titre = a.Type switch
                {
                    TypeAlerte.AbsencesRepetees => "Absences répétées",
                    TypeAlerte.RetardsRepetes => "Retards répétés",
                    _ => "Risque de décrochage",
                };
                var detail = !string.IsNullOrWhiteSpace(a.Message) ? a.Message!
                    : a.SeuilAtteint is { } seuil ? $"Seuil atteint : {seuil}." : "Une alerte d'absence est active pour cet élève.";
                alertes.Add(new AlerteFiche("danger", titre, detail, OngletsFiche.Presences));
            }

            if (signaux.AbsencesAJustifier > 0)
            {
                var n = signaux.AbsencesAJustifier;
                alertes.Add(new AlerteFiche(
                    "warn", $"{n} {Pluriel(n, "absence ou retard à justifier", "absences ou retards à justifier")}",
                    "En attente de justification par la direction.", OngletsFiche.Presences));
            }
        }

        if (documents is not null)
        {
            var manquantes = documents.Where(d => d.Obligatoire && !d.Fourni).Select(d => d.Nom).ToList();
            if (manquantes.Count > 0)
            {
                alertes.Add(new AlerteFiche(
                    "warn", $"{manquantes.Count} {Pluriel(manquantes.Count, "pièce obligatoire manquante", "pièces obligatoires manquantes")}",
                    string.Join(", ", manquantes), OngletsFiche.Documents));
            }
        }

        if (tuteurs is not null)
        {
            if (tuteurs.Count == 0)
            {
                alertes.Add(new AlerteFiche("warn", "Aucun tuteur enregistré", "Ajoutez au moins une personne à contacter pour cet élève.", null));
            }
            else if (!tuteurs.Any(t => t.ContactUrgence))
            {
                alertes.Add(new AlerteFiche("info", "Aucun contact d'urgence désigné", "Aucun des tuteurs n'est marqué comme contact d'urgence.", null));
            }
        }

        if (signaux is { InscriptionManquantePourAnneeEnCours: true } && dossierActif)
        {
            alertes.Add(new AlerteFiche("info", "Aucune inscription pour l'année en cours", "Cet élève n'est inscrit dans aucune classe cette année.", null));
        }

        return alertes;
    }
}
