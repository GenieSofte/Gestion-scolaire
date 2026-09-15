using GenieSoft.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>
/// Un seul point d'appel pour mapper les 4 colonnes de synchronisation
/// d'EntiteBase — chaque configuration d'entité (EleveConfiguration ici,
/// les autres à la généralisation) appelle cette extension au lieu de
/// répéter les mêmes 4 lignes builder.Property(...).
/// </summary>
public static class ConfigurationEntiteBaseExtensions
{
    public static void ConfigurerColonnesSynchronisation<TEntite>(this EntityTypeBuilder<TEntite> builder)
        where TEntite : EntiteBase
    {
        builder.Property(e => e.EstSupprime).HasColumnName("est_supprime").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.SupprimeLe).HasColumnName("supprime_le");
        builder.Property(e => e.SupprimeParId).HasColumnName("supprime_par_id");
        builder.Property(e => e.HorodatagesChamps).HasColumnName("horodatages_champs").IsRequired().HasDefaultValue("{}");
    }
}
