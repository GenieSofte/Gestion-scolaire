using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.Services;

/// <summary>La classe a atteint sa capacité (RAPPORT.md §136). <see cref="PeutForcer"/> : l'utilisateur connecté peut inscrire quand même
/// (administrateur), en le confirmant.</summary>
public sealed class ClasseCompleteException : DomainException
{
    public ClasseCompleteException(string classeNom, int effectif, int capacite, bool peutForcer)
        : base($"La classe {classeNom} est complète ({effectif}/{capacite} élèves)."
               + (peutForcer ? string.Empty : " Seul un administrateur peut inscrire au-delà de la capacité."))
    {
        ClasseNom = classeNom;
        Effectif = effectif;
        Capacite = capacite;
        PeutForcer = peutForcer;
    }

    public string ClasseNom { get; }

    public int Effectif { get; }

    public int Capacite { get; }

    public bool PeutForcer { get; }
}
