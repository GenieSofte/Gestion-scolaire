using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class DocumentGenereConfiguration : IEntityTypeConfiguration<DocumentGenere>
{
    public void Configure(EntityTypeBuilder<DocumentGenere> builder)
    {
        builder.ToTable("document_genere");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("document_genere_id");
        builder.Property(d => d.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(d => d.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(d => d.TypeDocument).HasColumnName("type_document").IsRequired().HasMaxLength(100);
        builder.Property(d => d.CheminFichier).HasColumnName("chemin_fichier").HasMaxLength(500);
        builder.Property(d => d.GenereLe).HasColumnName("genere_le").IsRequired();
        builder.Property(d => d.GenerePar).HasColumnName("genere_par");
        builder.Property(d => d.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(d => d.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(d => new { d.EtablissementId, d.EleveId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(d => d.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(d => d.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(d => d.GenerePar).OnDelete(DeleteBehavior.SetNull);
    }
}
