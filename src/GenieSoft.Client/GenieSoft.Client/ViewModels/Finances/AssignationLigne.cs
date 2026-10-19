using System;

namespace GenieSoft.Client.ViewModels.Finances;

/// <summary>Une ligne de l'onglet "Assignations" de FinancesView (Point 13.2 de l'audit,
/// traçabilité) — un élève ACTIF de l'établissement et son nombre d'assignations (échéanciers)
/// reçues, 0 compris : contrairement au tableau "Paiements" (qui ne groupe que sur les élèves
/// ayant déjà au moins un échéancier), cet onglet rend visible un élève jamais assigné.</summary>
public sealed class AssignationLigne
{
    public Guid EleveId { get; }
    public string Nom { get; }
    public string Matricule { get; }
    public string Classe { get; }
    public int NombreAssignations { get; }

    public bool JamaisAssigne => NombreAssignations == 0;
    public string NombreAssignationsLibelle => NombreAssignations switch
    {
        0 => "Aucune",
        1 => "1 assignation",
        _ => $"{NombreAssignations} assignations",
    };

    public AssignationLigne(Guid eleveId, string nom, string matricule, string classe, int nombreAssignations)
    {
        EleveId = eleveId;
        Nom = nom;
        Matricule = matricule;
        Classe = classe;
        NombreAssignations = nombreAssignations;
    }
}
