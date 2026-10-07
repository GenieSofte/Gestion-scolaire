using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;

namespace GenieSoft.Client.ViewModels.Portails;

/// <summary>Calculs partagés entre PortailEleveViewModel et
/// PortailParentViewModel (câblage sur données réelles, 2026-09-24) : les
/// deux écrans montrent le même élève (identité/classe/notes/alerte
/// présences), le Portail Parent ajoutant seulement Versements et
/// l'identité du tuteur — factorisé ici pour éviter de dupliquer deux fois
/// la même jointure Notes/Évaluations/Matières et le même calcul d'alerte
/// présences. Public : aucun <c>InternalsVisibleTo</c> n'existe entre ce
/// projet et GenieSoft.Client.Tests (vérifié, voir
/// ModalViewModelBase.Rattacher), et ce module doit être testable
/// directement.</summary>
public static class CalculsPortail
{
    /// <summary>Nom de la classe de l'inscription la plus récente de
    /// l'élève — même logique qu'ElevesFicheViewModel.ChargerAsync. "—" si
    /// l'élève n'a aucune inscription trouvée.</summary>
    public static string ResoudreClasseAffichee(
        IReadOnlyList<InscriptionApiDto> inscriptions, IReadOnlyList<ClasseApiDto> classes, Guid eleveId)
    {
        var inscription = inscriptions.LastOrDefault(i => i.EleveId == eleveId);
        if (inscription is null) return "—";
        return classes.FirstOrDefault(c => c.Id == inscription.ClasseId)?.Nom ?? "—";
    }

    /// <summary>Les notes de l'élève, jointes à leur évaluation (matière via
    /// IMatiereRepository, coefficient depuis l'évaluation). Appreciation
    /// toujours vide : NoteApiDto ne porte aucun champ appréciation
    /// (décision actée, pas de texte inventé) — la colonne est retirée des
    /// deux gabarits XAML (Tasks 5/7), le paramètre du record reste pour ne
    /// pas dupliquer NoteLigne. Une note dont l'évaluation est introuvable
    /// (orpheline) est filtrée plutôt qu'affichée avec des trous.</summary>
    public static List<NoteLigne> ConstruireNotes(
        IReadOnlyList<NoteApiDto> notes, IReadOnlyList<EvaluationApiDto> evaluations,
        IReadOnlyList<MatiereApiDto> matieres, Guid eleveId)
    {
        var evaluationsParId = evaluations.ToDictionary(e => e.Id);
        var nomsMatieres = matieres.ToDictionary(m => m.Id, m => m.Nom);
        var resultat = new List<NoteLigne>();

        foreach (var note in notes.Where(n => n.EleveId == eleveId))
        {
            if (!evaluationsParId.TryGetValue(note.EvaluationId, out var evaluation)) continue;

            var matiere = nomsMatieres.GetValueOrDefault(evaluation.MatiereId, "—");
            var coefficient = evaluation.Coefficient?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—";
            var noteAffichee = note.Absent ? "Absent" : note.Valeur?.ToString("0.##", CultureInfo.InvariantCulture) ?? "—";
            resultat.Add(new NoteLigne(matiere, coefficient, noteAffichee, ""));
        }

        return resultat;
    }

    /// <summary>Nombre d'absences/retards de l'élève en attente de
    /// justification — alimente le panneau "Alertes" des deux portails
    /// (bonus réel de la spec, remplace le texte figé "Aucune alerte
    /// active.").</summary>
    public static int CompterAbsencesEnAttente(IReadOnlyList<PresenceApiDto> presences, Guid eleveId) =>
        presences.Count(p => p.EleveId == eleveId && p.JustificationStatut == StatutJustificationApi.EnAttente);

    /// <summary>Un VersementLigne par échéancier de l'élève (Portail Parent
    /// seulement) — réglé (Solde <= 0, avec la date et le reçu du DERNIER
    /// paiement rattaché à cet échéancier) ou à venir (Solde > 0,
    /// échéance affichée si connue). Ordonnés par échéance croissante (nulls
    /// en dernier) pour un numérotage "Versement N sur M" stable.</summary>
    public static List<VersementLigne> ConstruireVersements(
        IReadOnlyList<EcheancierApiDto> echeanciers, IReadOnlyList<PaiementApiDto> paiements, Guid eleveId)
    {
        var echeanciersEleve = echeanciers
            .Where(e => e.EleveId == eleveId)
            .OrderBy(e => e.Echeance ?? DateTime.MaxValue)
            .ToList();

        var resultat = new List<VersementLigne>();
        for (var i = 0; i < echeanciersEleve.Count; i++)
        {
            var echeancier = echeanciersEleve[i];
            var libelle = $"Versement {i + 1} sur {echeanciersEleve.Count}";
            var montant = echeancier.MontantReduction > 0
                ? $"{FormaterFcfa(echeancier.MontantTotal - echeancier.MontantReduction)} FCFA (réduction de {FormaterFcfa(echeancier.MontantReduction)} FCFA appliquée)"
                : $"{FormaterFcfa(echeancier.MontantTotal)} FCFA";

            if (echeancier.Solde <= 0)
            {
                var dernierPaiement = paiements
                    .Where(p => p.EcheancierId == echeancier.Id)
                    .OrderByDescending(p => p.DatePaiement)
                    .FirstOrDefault();
                var statutTexte = dernierPaiement is not null
                    ? $"Réglé le {dernierPaiement.DatePaiement.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : "Réglé";
                resultat.Add(new VersementLigne(libelle, montant, statutTexte, AVenir: false, Echeance: null, RecuId: dernierPaiement?.RecuId));
            }
            else
            {
                var echeance = echeancier.Echeance is { } date
                    ? $"échéance {date.ToString("d MMM yyyy", CultureInfo.GetCultureInfo("fr-FR"))}"
                    : null;
                resultat.Add(new VersementLigne(libelle, montant, "", AVenir: true, Echeance: echeance, RecuId: null));
            }
        }

        return resultat;
    }

    /// <summary>Le premier tuteur lié à l'élève (par ordre de la liste
    /// renvoyée par le repository) — décision de portée actée : un élève
    /// avec plusieurs tuteurs n'affiche que le premier en V1 (voir la spec
    /// 2026-09-24, section "Hors périmètre"). "—" si aucun lien/tuteur
    /// résolu.</summary>
    public static string ResoudrePremierTuteurAffiche(
        IReadOnlyList<EleveTuteurApiDto> liens, IReadOnlyList<TuteurApiDto> tuteurs, Guid eleveId)
    {
        var lien = liens.FirstOrDefault(l => l.EleveId == eleveId);
        if (lien is null) return "—";
        var tuteur = tuteurs.FirstOrDefault(t => t.Id == lien.TuteurId);
        return tuteur is null ? "—" : $"Tuteur : {tuteur.Prenom} {tuteur.Nom}";
    }

    /// <summary>Élève de démonstration utilisé en repli quand
    /// ContextePortailEleve.Prochain est absent — "Aminata Souleymane", même
    /// élève que le repli d'ElevesFicheViewModel/TableauDeBordEnseignantViewModel.
    /// Un vrai EleveLigne (pas un tuple), mais purement local à l'affichage :
    /// RetourFicheCommand (Tasks 4/6) ne le retransmet jamais à la Fiche Élève
    /// (il pose ContexteFicheEleve.Prochain à null quand ce repli a servi),
    /// pour ne pas exposer un élève inexistant en base aux actions d'écriture
    /// de la Fiche Élève.</summary>
    public static EleveLigne CreerEleveDemonstration() =>
        new(Guid.NewGuid(), "Aminata", "Souleymane", "NE-LSA-2026-0107", true);

    /// <summary>Espace normal (U+0020) comme séparateur de milliers, pas
    /// l'espace insécable de la culture fr-FR de .NET — même convention que
    /// PaiementLigne/FinancesViewModel/RecuViewModel.</summary>
    private static string FormaterFcfa(decimal montant) => montant.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
}
