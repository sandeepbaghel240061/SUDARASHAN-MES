using MES.Domain.Recipes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MES.Infrastructure.Persistence.Configurations;

// ---- recipes schema (master recipes and batch records) --------------------------------------------

internal sealed class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(recipe => recipe.Code).HasMaxLength(50).IsRequired();
        builder.Property(recipe => recipe.Revision).HasMaxLength(50).IsRequired();
        builder.Property(recipe => recipe.Name).HasMaxLength(200).IsRequired();
        builder.Property(recipe => recipe.ProductMaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(recipe => recipe.BatchSize).HasPrecision(18, 4);
        builder.Property(recipe => recipe.UomCode).HasMaxLength(20).IsRequired();
        builder.Property(recipe => recipe.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(recipe => recipe.ReleasedBy).HasMaxLength(256);
        builder.HasMany(recipe => recipe.Phases).WithOne().HasForeignKey(phase => phase.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(recipe => recipe.Ingredients).WithOne().HasForeignKey(ingredient => ingredient.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(recipe => recipe.Phases).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(recipe => recipe.Ingredients).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(Recipe.Code), nameof(Recipe.Revision)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
    }
}

internal sealed class RecipePhaseConfiguration : IEntityTypeConfiguration<RecipePhase>
{
    public void Configure(EntityTypeBuilder<RecipePhase> builder)
    {
        builder.ToTable("RecipePhases", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(phase => phase.Name).HasMaxLength(200).IsRequired();
        builder.Property(phase => phase.Instruction).HasMaxLength(1000);
        builder.HasMany(phase => phase.Parameters).WithOne().HasForeignKey(parameter => parameter.PhaseId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(phase => phase.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(phase => new { phase.RecipeId, phase.Sequence }).IsUnique();
    }
}

internal sealed class RecipeParameterConfiguration : IEntityTypeConfiguration<RecipeParameter>
{
    public void Configure(EntityTypeBuilder<RecipeParameter> builder)
    {
        builder.ToTable("RecipeParameters", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(parameter => parameter.Name).HasMaxLength(100).IsRequired();
        builder.Property(parameter => parameter.Unit).HasMaxLength(20);
        builder.Property(parameter => parameter.Target).HasPrecision(18, 4);
        builder.Property(parameter => parameter.Minimum).HasPrecision(18, 4);
        builder.Property(parameter => parameter.Maximum).HasPrecision(18, 4);
    }
}

internal sealed class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("RecipeIngredients", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(ingredient => ingredient.MaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(ingredient => ingredient.QuantityPerBatch).HasPrecision(18, 4);
        builder.Property(ingredient => ingredient.TolerancePercent).HasPrecision(9, 4);
    }
}

internal sealed class BatchConfiguration : IEntityTypeConfiguration<Batch>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batches", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(batch => batch.Number).HasMaxLength(50).IsRequired();
        builder.Property(batch => batch.RecipeCode).HasMaxLength(50).IsRequired();
        builder.Property(batch => batch.RecipeRevision).HasMaxLength(50).IsRequired();
        builder.Property(batch => batch.ProductMaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(batch => batch.PlannedQuantity).HasPrecision(18, 4);
        builder.Property(batch => batch.ActualQuantity).HasPrecision(18, 4);
        builder.Property(batch => batch.UomCode).HasMaxLength(20).IsRequired();
        builder.Property(batch => batch.ProductionOrderNumber).HasMaxLength(50);
        builder.Property(batch => batch.ProductLotNumber).HasMaxLength(50);
        builder.Property(batch => batch.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(batch => batch.AbortReason).HasMaxLength(500);
        builder.HasMany(batch => batch.Phases).WithOne().HasForeignKey(phase => phase.BatchId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(batch => batch.Ingredients).WithOne().HasForeignKey(ingredient => ingredient.BatchId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(batch => batch.Phases).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(batch => batch.Ingredients).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex("TenantId", nameof(Batch.Number)).IsUnique().HasFilter(Schemas.NotDeletedFilterToken);
        builder.HasIndex(batch => batch.Status);
    }
}

internal sealed class BatchPhaseConfiguration : IEntityTypeConfiguration<BatchPhase>
{
    public void Configure(EntityTypeBuilder<BatchPhase> builder)
    {
        builder.ToTable("BatchPhases", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(phase => phase.Name).HasMaxLength(200).IsRequired();
        builder.Property(phase => phase.Instruction).HasMaxLength(1000);
        builder.Property(phase => phase.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(phase => phase.StartedBy).HasMaxLength(256);
        builder.Property(phase => phase.CompletedBy).HasMaxLength(256);
        builder.HasMany(phase => phase.Values).WithOne().HasForeignKey(value => value.PhaseId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(phase => phase.Values).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(phase => new { phase.BatchId, phase.Sequence }).IsUnique();
    }
}

internal sealed class BatchValueConfiguration : IEntityTypeConfiguration<BatchValue>
{
    public void Configure(EntityTypeBuilder<BatchValue> builder)
    {
        builder.ToTable("BatchValues", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(value => value.Name).HasMaxLength(100).IsRequired();
        builder.Property(value => value.Unit).HasMaxLength(20);
        builder.Property(value => value.Target).HasPrecision(18, 4);
        builder.Property(value => value.Minimum).HasPrecision(18, 4);
        builder.Property(value => value.Maximum).HasPrecision(18, 4);
        builder.Property(value => value.ActualValue).HasPrecision(18, 4);
        builder.Property(value => value.DeviationNote).HasMaxLength(500);
        builder.Property(value => value.RecordedBy).HasMaxLength(256);
    }
}

internal sealed class BatchIngredientConfiguration : IEntityTypeConfiguration<BatchIngredient>
{
    public void Configure(EntityTypeBuilder<BatchIngredient> builder)
    {
        builder.ToTable("BatchIngredients", Schemas.Recipes);
        Cfg.Auditable(builder);
        builder.Property(ingredient => ingredient.MaterialCode).HasMaxLength(50).IsRequired();
        builder.Property(ingredient => ingredient.PlannedQuantity).HasPrecision(18, 4);
        builder.Property(ingredient => ingredient.TolerancePercent).HasPrecision(9, 4);
        builder.Property(ingredient => ingredient.ActualQuantity).HasPrecision(18, 4);
        builder.Property(ingredient => ingredient.LotNumber).HasMaxLength(50);
        builder.Property(ingredient => ingredient.DeviationNote).HasMaxLength(500);
        builder.Ignore(ingredient => ingredient.LowerLimit);
        builder.Ignore(ingredient => ingredient.UpperLimit);
    }
}
