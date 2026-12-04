using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class DocumentEnseignantConfiguration : IEntityTypeConfiguration<DocumentEnseignant>
{
    public void Configure(EntityTypeBuilder<DocumentEnseignant> builder)
    {
        builder.ToTable("document_enseignant");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("document_enseignant_id");
        builder.Property(d => d.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(d => d.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(d => d.Type).HasColumnName("type").IsRequired().HasMaxLength(50);
        builder.Property(d => d.NomFichier).HasColumnName("nom_fichier").IsRequired().HasMaxLength(255);
        builder.Property(d => d.TypeContenu).HasColumnName("type_contenu").IsRequired().HasMaxLength(100);
        builder.Property(d => d.Contenu).HasColumnName("contenu").IsRequired();
        builder.Property(d => d.Empreinte).HasColumnName("empreinte").IsRequired().HasMaxLength(64).HasDefaultValue("");
        builder.Property(d => d.Taille).HasColumnName("taille").IsRequired().HasDefaultValue(0L);
        builder.Property(d => d.CleStockage).HasColumnName("cle_stockage").HasMaxLength(200);
        builder.Property(d => d.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(d => d.DateModification).HasColumnName("date_modification");

        builder.HasIndex(d => new { d.EnseignantId, d.Type }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(d => d.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(d => d.EnseignantId).OnDelete(DeleteBehavior.Cascade);
    }
}
