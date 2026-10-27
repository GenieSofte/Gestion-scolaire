namespace GenieSoft.Domain.Enums;

/// <summary>Statut d'une carte scolaire du registre (RAPPORT.md §127.6-D) : « Valable » devient « Remplacée » ou « Perdue », jamais l'inverse.</summary>
public enum StatutCarteScolaire
{
    Valable,
    Remplacee,
    Perdue
}
