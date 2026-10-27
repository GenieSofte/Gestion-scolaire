using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Lit/écrit l'unique ligne de cache de session dans SessionAuthentificationLocale.</summary>
public sealed class GestionnaireSessionLocale
{
    private readonly GenieSoftLocalDbContext _contexte;

    public GestionnaireSessionLocale(GenieSoftLocalDbContext contexte) => _contexte = contexte;

    public async Task EnregistrerAsync(string jeton, Guid etablissementId, Guid utilisateurId, CancellationToken ct)
    {
        var expiration = JwtHelper.ExtraireExpiration(jeton);
        var existantes = await _contexte.SessionsAuthentificationLocale.ToListAsync(ct);
        _contexte.SessionsAuthentificationLocale.RemoveRange(existantes);
        _contexte.SessionsAuthentificationLocale.Add(new SessionAuthentificationLocale(jeton, expiration, etablissementId, utilisateurId));
        await _contexte.SaveChangesAsync(ct);
    }

    public Task<SessionAuthentificationLocale?> ObtenirAsync(CancellationToken ct) =>
        _contexte.SessionsAuthentificationLocale.SingleOrDefaultAsync(ct);

    /// <summary>Retire le jeton gardé (déconnexion) : la synchronisation ne doit jamais repartir avec le jeton d'un compte qui n'est plus là.</summary>
    public void Effacer()
    {
        _contexte.SessionsAuthentificationLocale.RemoveRange(_contexte.SessionsAuthentificationLocale.ToList());
        _contexte.SaveChanges();
    }
}
