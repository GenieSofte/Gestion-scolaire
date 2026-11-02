using System;
using System.Collections.Generic;

namespace GenieSoft.Client.Services;

// Modèles de lecture de la Fiche Enseignant et du Tableau de bord enseignant (RAPPORT.md §108). Aucune logique : ce sont les lignes telles que la base les donne ;
// la mise en forme (libellés, accords, alertes) vit dans PresentationFicheEnseignant, où elle est testable sans base.

/// <summary>Identité à jour d'un enseignant, relue en base à chaque ouverture de la fiche et après chaque modification.</summary>
public sealed record IdentiteEnseignant(
    Guid Id,
    string Prenom,
    string Nom,
    Guid StatutEnseignantId,
    string? StatutLibelle,
    bool Actif,
    string? CodeEnseignant,
    string? Sexe,
    string? Telephone,
    string? Qualification,
    string? Specialite,
    string? Email,
    IReadOnlyList<Guid> MatiereIds,
    DateTime DateCreation,
    string? NumeroCarteIdentite = null,
    int? AnneesExperience = null);

/// <summary>Année scolaire de l'établissement (la fiche et le tableau de bord travaillent « par année »).</summary>
public sealed record AnneeFiche(Guid Id, string Libelle, DateTime Debut, DateTime Fin)
{
    /// <summary>Vrai si <paramref name="jour"/> tombe dans l'année (bornes comprises).</summary>
    public bool EstEnCoursLe(DateTime jour) => Debut.Date <= jour.Date && jour.Date <= Fin.Date;
}

/// <summary>Matière qu'un enseignant est qualifié pour enseigner, indépendamment de toute classe (EnseignantMatiere).</summary>
public sealed record MatiereEnseignee(Guid Id, string Nom);

/// <summary>Une affectation de l'enseignant : une matière dans une classe, pour une année, avec l'effectif réel de la classe cette année-là.</summary>
public sealed record AffectationFiche(
    Guid AffectationId,
    Guid ClasseId,
    string Classe,
    string? Salle,
    Guid MatiereId,
    string Matiere,
    Guid AnneeId,
    string Annee,
    DateTime AnneeDebut,
    bool ProfesseurPrincipal,
    decimal? HeuresParSemaine,
    int Effectif);

/// <summary>Un créneau de l'emploi du temps de l'enseignant (jour 1 = lundi … 7 = dimanche).</summary>
public sealed record CreneauFiche(Guid Id, Guid ClasseId, string Classe, string Matiere, int JourSemaine, TimeSpan Debut, TimeSpan Fin, string? Salle);

/// <summary>Absences et retards de cette classe qui attendent une justification.</summary>
public sealed record AbsenceClasse(Guid ClasseId, string Classe, int Nombre);

/// <summary>Ce qui demande l'attention autour d'un enseignant, compté en base pour les années demandées : sert aux alertes de la fiche, au tableau de bord et à la modale d'archivage.</summary>
public sealed record SignauxEnseignant(
    int ClassesTitulaire,
    int Creneaux,
    int EvaluationsEnBrouillon,
    IReadOnlyList<AbsenceClasse> AbsencesEnAttente)
{
    public int NombreAbsencesEnAttente
    {
        get
        {
            var total = 0;
            foreach (var a in AbsencesEnAttente)
            {
                total += a.Nombre;
            }

            return total;
        }
    }
}

/// <summary>Établissement et réglages utiles au tableau de bord (nom, délai de justification des absences).</summary>
public sealed record ContexteEtablissementEnseignant(string NomEtablissement, int DelaiJustificationJours);
