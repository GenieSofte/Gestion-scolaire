namespace GenieSoft.Application.Common.Exceptions;

/// <summary>Action refusée sur l'administrateur principal (RAPPORT.md §154) : le message dit quoi faire à la place.</summary>
public sealed class AdministrateurPrincipalProtegeException(string message) : Exception(message);
