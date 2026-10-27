using System;
using System.Collections.Generic;

namespace GenieSoft.Client.Services;

/// <summary>Transmet à la prochaine construction de CartesClasseViewModel (RAPPORT.md §127.6-C, lot 3) les élèves cochés dans la liste des élèves, ou la
/// classe à ouvrir — même patron que ContexteDocumentEleve : lu une seule fois par le constructeur, puis remis à null.</summary>
public sealed record ContexteCartesClasse(IReadOnlyList<Guid>? Eleves, Guid? ClasseId)
{
    public static ContexteCartesClasse? Prochain { get; set; }
}
