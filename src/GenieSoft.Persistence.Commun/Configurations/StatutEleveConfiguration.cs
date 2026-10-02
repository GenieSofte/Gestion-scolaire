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


        // RAPPORT.md §39.2 : rien n'empêchait un doublon avant cet index (le même
        // code créé plusieurs fois dans le même établissement, bug réel rencontré
        // via scripts/seed-demo-data.sh relancé sans garde d'idempotence). La 409
        // "Cette ressource existe déjà." est déjà gérée de façon générique par
        // GestionnaireExceptionsGlobalMiddleware. Scope volontairement laissé aux
        // statuts d'établissement (EtablissementId non nul) : deux statuts
        // "Systeme" partagent EtablissementId=null, que Postgres ne traite jamais
        // comme égal à lui-même dans un index unique.
        //
        // Posé dans une migration séparée (AjoutIndexUniqueStatutEleve) de celle
        // qui ajoute compte_comme_actif/les champs Eleve : la création de cet
        // index échoue tant que des doublons existent déjà en base, alors que les
        // autres colonnes, elles, s'ajoutent sans condition — scinder permet
        // d'appliquer l'un sans attendre que l'autre soit résolu (RAPPORT.md
        // §39.9/§39.10).
        builder.HasIndex(s => new { s.EtablissementId, s.Code }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
