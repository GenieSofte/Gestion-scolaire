using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Services;

/// <summary>Travail 8 : LE type d'enseignement de l'école, lu une fois et partagé par tous les écrans. Une école est
/// générale OU professionnelle. Null = pas encore choisi (ou les deux, erreur d'avant la règle) : rien n'est masqué.</summary>
public static class ProfilEnseignement
{
    private static Task<TypeEnseignementApi?>? _lecture;

    public static Task<TypeEnseignementApi?> LireAsync() => _lecture ??= LireDepuisBaseAsync();

    /// <summary>À appeler après un changement du type (Paramètres) : la lecture suivante relit la base.</summary>
    public static void Oublier() => _lecture = null;

    /// <summary>Fixe le type sans lire la base (tests d'écran : la base réelle ne doit pas être touchée).</summary>
    public static void Definir(TypeEnseignementApi? type) => _lecture = Task.FromResult(type);

    /// <summary>Le type unique, ou null s'il n'y en a pas exactement un.</summary>
    public static TypeEnseignementApi? Deduire(IEnumerable<TypeEnseignementApi> actifs)
    {
        var distincts = actifs.Distinct().ToList();
        return distincts.Count == 1 ? distincts[0] : null;
    }

    /// <summary>Vrai si l'élément propre à <paramref name="type"/> doit s'afficher : toujours, tant que l'école n'a pas un type unique.</summary>
    public static bool Concerne(TypeEnseignementApi? profil, TypeEnseignementApi type) => profil is null || profil == type;

    private static async Task<TypeEnseignementApi?> LireDepuisBaseAsync()
    {
        try
        {
            var depot = ConteneurApplication.Fournisseur.GetRequiredService<IEtablissementTypeEnseignementRepository>();
            var actifs = await depot.ObtenirTypesEnseignementActifsAsync(CancellationToken.None);
            return Deduire(actifs.Select(a => a.TypeEnseignement));
        }
        catch (Exception)
        {
            // Lecture impossible : on ne masque rien (mieux vaut trop montrer que cacher à tort) et on relira la prochaine fois.
            _lecture = null;
            return null;
        }
    }
}
