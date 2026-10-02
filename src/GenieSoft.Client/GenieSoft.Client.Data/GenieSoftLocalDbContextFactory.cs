using Microsoft.EntityFrameworkCore.Design;

namespace GenieSoft.Client.Data;

/// <summary>
/// Permet à l'outillage `dotnet ef migrations add` d'instancier
/// <see cref="GenieSoftLocalDbContext"/> sans passer par un hôte générique
/// (ce projet n'en a pas, contrairement à GenieSoft.Api) : le chemin de
/// fichier n'a aucune importance, l'outil ne fait que lire le modèle courant
/// (OnModelCreating) pour le comparer à la dernière migration — aucune
/// connexion réelle n'est ouverte pour générer une migration.
/// </summary>
public sealed class GenieSoftLocalDbContextFactory : IDesignTimeDbContextFactory<GenieSoftLocalDbContext>
{
    public GenieSoftLocalDbContext CreateDbContext(string[] args) =>
        new(GenieSoftLocalDbContext.CreerOptions("design-time.db"));
}
