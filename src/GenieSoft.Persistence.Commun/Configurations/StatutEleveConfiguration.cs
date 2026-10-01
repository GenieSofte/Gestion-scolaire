using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class StatutEleveConfiguration : IEntityTypeConfiguration<StatutEleve>
{
    public void Configure(EntityTypeBuilder<StatutEleve> builder)
    {
        builder.ToTable("statut_eleve");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("statut_eleve_id");
        builder.Property(s => s.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(s => s.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(100);
        builder.Property(s => s.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(s => s.CompteCommeActif).HasColumnName("compte_comme_actif").IsRequired().HasDefaultValue(true);
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // RAPPORT.md §39 : rien n'empêchait un doublon avant cet index (le
        // même code créé plusieurs fois dans le même établissement) — la
        // 409 "Cette ressource existe déjà." est déjà gérée de façon
        // générique par GestionnaireExceptionsGlobalMiddleware, aucun code
        // de contrôleur à écrire en plus. Scope volontairement laissé aux
        // statuts d'établissement (EtablissementId non nul) : deux statuts
        // "Systeme" partagent EtablissementId=null, que Postgres ne traite
        // jamais comme égal à lui-même dans un index unique — en pratique
        // sans effet aujourd'hui, aucun code n'émet Systeme=true hors tests.
        builder.HasIndex(s => new { s.EtablissementId, s.Code }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
