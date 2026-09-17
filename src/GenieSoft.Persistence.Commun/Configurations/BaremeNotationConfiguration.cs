using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class BaremeNotationConfiguration : IEntityTypeConfiguration<BaremeNotation>
{
    public void Configure(EntityTypeBuilder<BaremeNotation> builder)
    {
        builder.ToTable("bareme_notation");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("bareme_id");
        builder.Property(b => b.NoteMaximale).HasColumnName("note_maximale").HasColumnType("decimal(5,2)").IsRequired();
        builder.Property(b => b.RegleArrondi).HasColumnName("regle_arrondi").HasMaxLength(20);
        builder.Property(b => b.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(b => b.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(b => b.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(b => b.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(b => b.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
