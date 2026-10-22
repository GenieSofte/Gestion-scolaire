using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>
/// Tri commun des erreurs d'une opération groupée (duplication d'une année, affectation de
/// plusieurs matières à une classe…) : les refus métier et les pannes réseau se consignent pour
/// être annoncés à l'utilisateur sans interrompre le reste du lot ; l'annulation voulue par
/// l'utilisateur et les erreurs de programmation remontent.
/// </summary>
internal static class ErreursOperation
{
    public static bool EstAttendue(Exception ex, CancellationToken ct) =>
        ex is AppelApiEchoueException or DomainException or System.Net.Http.HttpRequestException
        || (ex is TaskCanceledException && !ct.IsCancellationRequested);

    /// <summary>Phrase destinée à l'utilisateur : le message d'un refus métier tel quel, jamais le
    /// texte technique d'une panne réseau.</summary>
    public static string MessagePourUtilisateur(Exception ex) =>
        ex is System.Net.Http.HttpRequestException or TaskCanceledException
            ? TraducteurErreurs.VersMessageHumain(ex)
            : ex.Message;
}
