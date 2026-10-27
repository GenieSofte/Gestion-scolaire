using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>visuel_officiel</c> (RAPPORT.md §127.5, lot 4) : la signature et le cachet de l'établissement, en PNG, dans la base (chiffrée par
/// SQLCipher sur le poste), jamais dans un fichier en clair. L'index sur (établissement, type) n'est volontairement PAS unique : deux postes hors
/// ligne peuvent déposer la même image ; la règle « une seule image active de chaque type » est revalidée par le serveur au push.</summary>
public sealed class VisuelOfficielConfiguration : IEntityTypeConfiguration<VisuelOfficiel>
{
    public void Configure(EntityTypeBuilder<VisuelOfficiel> builder)
    {
        builder.ToTable("visuel_officiel");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("visuel_officiel_id");
        builder.Property(v => v.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(v => v.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(v => v.Contenu).HasColumnName("contenu").IsRequired();
        builder.Property(v => v.Largeur).HasColumnName("largeur").IsRequired();
        builder.Property(v => v.Hauteur).HasColumnName("hauteur").IsRequired();
        builder.Property(v => v.Empreinte).HasColumnName("empreinte").HasMaxLength(64).IsRequired();
        builder.Property(v => v.DeposeLe).HasColumnName("depose_le").IsRequired();
        builder.Property(v => v.DeposeParId).HasColumnName("depose_par_id");
        builder.Property(v => v.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(v => v.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(v => new { v.EtablissementId, v.Type });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(v => v.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(v => v.DeposeParId).OnDelete(DeleteBehavior.Restrict);
    }
}
