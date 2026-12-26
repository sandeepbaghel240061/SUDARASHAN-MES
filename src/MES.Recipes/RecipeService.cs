using MES.Application.Abstractions;
using MES.Application.Common;
using MES.Domain.Audit;
using MES.Domain.Recipes;
using MES.Shared.Paging;
using MES.Shared.Security;
using MES.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace MES.Recipes;

public interface IRecipeService
{
    Task<RecipeDto> CreateAsync(CreateRecipeRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<RecipeDto>> ListAsync(PageRequest page, RecipeFilter filter, CancellationToken cancellationToken = default);
    Task<RecipeDto> GetAsync(Guid recipeId, CancellationToken cancellationToken = default);
    Task<RecipeDto> AddPhaseAsync(Guid recipeId, AddRecipePhaseRequest request, CancellationToken cancellationToken = default);
    Task<RecipeDto> AddIngredientAsync(Guid recipeId, AddRecipeIngredientRequest request, CancellationToken cancellationToken = default);
    Task<RecipeDto> AddParameterAsync(Guid recipeId, AddRecipeParameterRequest request, CancellationToken cancellationToken = default);
    Task<RecipeDto> ReleaseAsync(Guid recipeId, CancellationToken cancellationToken = default);
    Task<RecipeDto> MakeObsoleteAsync(Guid recipeId, CancellationToken cancellationToken = default);
    Task<RecipeDto> NewRevisionAsync(Guid recipeId, NewRevisionRequest request, CancellationToken cancellationToken = default);
}

public interface IBatchService
{
    Task<BatchDto> CreateAsync(CreateBatchRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<BatchDto>> ListAsync(PageRequest page, BatchFilter filter, CancellationToken cancellationToken = default);
    Task<BatchDto> GetAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<BatchDto> StartAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<BatchDto> WeighIngredientAsync(Guid batchId, Guid ingredientId, WeighIngredientRequest request, CancellationToken cancellationToken = default);
    Task<BatchDto> StartPhaseAsync(Guid batchId, int sequence, CancellationToken cancellationToken = default);
    Task<BatchDto> RecordValueAsync(Guid batchId, int sequence, RecordBatchValueRequest request, CancellationToken cancellationToken = default);
    Task<BatchDto> CompletePhaseAsync(Guid batchId, int sequence, CancellationToken cancellationToken = default);
    Task<BatchDto> CompleteAsync(Guid batchId, CompleteBatchRequest request, CancellationToken cancellationToken = default);
    Task<BatchDto> AbortAsync(Guid batchId, AbortBatchRequest request, CancellationToken cancellationToken = default);
}

internal sealed class RecipeService(
    IApplicationDbContext db,
    IAccessGuard guard,
    IAuditTrail audit,
    IClock clock,
    IRecordSigner recordSigner,
    Microsoft.Extensions.Options.IOptions<ESignatureOptions> signatureOptions) : IRecipeService, IBatchService
{
    // ---- recipes ----------------------------------------------------------------------------------

    public async Task<RecipeDto> CreateAsync(CreateRecipeRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Manage, cancellationToken);
        var materialCode = (request.ProductMaterialCode ?? string.Empty).Trim().ToUpperInvariant();
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == materialCode, cancellationToken)
            ?? throw new ValidationFailedException("productMaterialCode", $"Material {materialCode} does not exist.");
        var unitCode = string.IsNullOrWhiteSpace(request.UomCode)
            ? await db.UnitsOfMeasure.AsNoTracking().Where(unit => unit.Id == material.BaseUomId).Select(unit => unit.Code).FirstAsync(cancellationToken)
            : request.UomCode.Trim().ToUpperInvariant();
        var recipe = new Recipe(request.Code, request.Revision, request.Name, material.Id, material.Code, request.BatchSize, unitCode);
        if (await db.Recipes.AnyAsync(existing => existing.Code == recipe.Code && existing.Revision == recipe.Revision, cancellationToken))
        {
            throw new ConflictException($"Recipe {recipe.Code} revision {recipe.Revision} already exists.");
        }
        db.Recipes.Add(recipe);
        audit.Record(AuditAction.BusinessEvent, nameof(Recipe), recipe.Id.ToString(), $"Recipe {recipe.Code} revision {recipe.Revision} created");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<PagedResult<RecipeDto>> ListAsync(PageRequest page, RecipeFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Read, cancellationToken);
        var recipes = RecipeQuery(db.Recipes.AsNoTracking());
        if (filter.Status is { } status)
        {
            recipes = recipes.Where(recipe => recipe.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.ProductMaterialCode))
        {
            var code = filter.ProductMaterialCode.Trim().ToUpperInvariant();
            recipes = recipes.Where(recipe => recipe.ProductMaterialCode == code);
        }
        if (!string.IsNullOrWhiteSpace(page.Search))
        {
            var pattern = QueryExtensions.LikePattern(page.Search);
            recipes = recipes.Where(recipe => EF.Functions.Like(recipe.Code.ToUpper(), pattern, "\\") || EF.Functions.Like(recipe.Name.ToUpper(), pattern, "\\"));
        }
        var total = await recipes.CountAsync(cancellationToken);
        var pageOfRecipes = await recipes.OrderBy(recipe => recipe.Code).ThenBy(recipe => recipe.Revision)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<RecipeDto>(pageOfRecipes.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    public async Task<RecipeDto> GetAsync(Guid recipeId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Read, cancellationToken);
        return ToDto(await LoadRecipeAsync(recipeId, cancellationToken));
    }

    public async Task<RecipeDto> AddPhaseAsync(Guid recipeId, AddRecipePhaseRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Manage, cancellationToken);
        var recipe = await LoadRecipeAsync(recipeId, cancellationToken);
        var phase = recipe.AddPhase(request.Name, request.Instruction);
        db.RecipePhases.Add(phase);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<RecipeDto> AddIngredientAsync(Guid recipeId, AddRecipeIngredientRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Manage, cancellationToken);
        var recipe = await LoadRecipeAsync(recipeId, cancellationToken);
        var code = (request.MaterialCode ?? string.Empty).Trim().ToUpperInvariant();
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(existing => existing.Code == code, cancellationToken)
            ?? throw new ValidationFailedException("materialCode", $"Material {code} does not exist.");
        var ingredient = recipe.AddIngredient(material.Id, material.Code, request.QuantityPerBatch, request.TolerancePercent);
        db.RecipeIngredients.Add(ingredient);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<RecipeDto> AddParameterAsync(Guid recipeId, AddRecipeParameterRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Manage, cancellationToken);
        var recipe = await LoadRecipeAsync(recipeId, cancellationToken);
        var parameter = recipe.AddParameter(request.PhaseSequence, request.Name, request.Unit, request.Target, request.Minimum, request.Maximum, request.IsCritical);
        db.RecipeParameters.Add(parameter);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<RecipeDto> ReleaseAsync(Guid recipeId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Release, cancellationToken);
        var recipe = await LoadRecipeAsync(recipeId, cancellationToken);
        recipe.Release(clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(Recipe), recipe.Id.ToString(), $"Recipe {recipe.Code} revision {recipe.Revision} released");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<RecipeDto> MakeObsoleteAsync(Guid recipeId, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Release, cancellationToken);
        var recipe = await LoadRecipeAsync(recipeId, cancellationToken);
        recipe.MakeObsolete();
        audit.Record(AuditAction.BusinessEvent, nameof(Recipe), recipe.Id.ToString(), $"Recipe {recipe.Code} revision {recipe.Revision} made obsolete");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(recipe);
    }

    public async Task<RecipeDto> NewRevisionAsync(Guid recipeId, NewRevisionRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Manage, cancellationToken);
        var source = await LoadRecipeAsync(recipeId, cancellationToken);
        var revision = new Recipe(source.Code, request.Revision, source.Name, source.ProductMaterialId, source.ProductMaterialCode, source.BatchSize, source.UomCode);
        if (await db.Recipes.AnyAsync(existing => existing.Code == revision.Code && existing.Revision == revision.Revision, cancellationToken))
        {
            throw new ConflictException($"Recipe {revision.Code} revision {revision.Revision} already exists.");
        }
        foreach (var ingredient in source.Ingredients)
        {
            revision.AddIngredient(ingredient.MaterialId, ingredient.MaterialCode, ingredient.QuantityPerBatch, ingredient.TolerancePercent);
        }
        foreach (var phase in source.Phases.OrderBy(existing => existing.Sequence))
        {
            var copy = revision.AddPhase(phase.Name, phase.Instruction);
            foreach (var parameter in phase.Parameters)
            {
                revision.AddParameter(copy.Sequence, parameter.Name, parameter.Unit, parameter.Target, parameter.Minimum, parameter.Maximum, parameter.IsCritical);
            }
        }
        db.Recipes.Add(revision);
        audit.Record(AuditAction.BusinessEvent, nameof(Recipe), revision.Id.ToString(), $"Recipe {revision.Code} revision {revision.Revision} created from {source.Revision}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(revision);
    }

    // ---- batches ----------------------------------------------------------------------------------

    public async Task<BatchDto> CreateAsync(CreateBatchRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Execute, cancellationToken);
        var recipe = await LoadRecipeAsync(request.RecipeId, cancellationToken);
        var number = await DocumentNumbering.NextAsync(
            "BAT", clock.UtcNow, db.Batches.IgnoreQueryFilters().Select(existing => existing.Number), db.Batches.Local.Select(existing => existing.Number), cancellationToken);
        var batch = new Batch(number, recipe, request.PlannedQuantity, request.ProductionOrderNumber);
        db.Batches.Add(batch);
        audit.Record(AuditAction.BusinessEvent, nameof(Batch), batch.Id.ToString(), $"Batch {number} created from recipe {recipe.Code} revision {recipe.Revision}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(batch);
    }

    public async Task<PagedResult<BatchDto>> ListAsync(PageRequest page, BatchFilter filter, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Read, cancellationToken);
        var batches = BatchQuery(db.Batches.AsNoTracking());
        if (filter.Status is { } status)
        {
            batches = batches.Where(batch => batch.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(filter.RecipeCode))
        {
            var code = filter.RecipeCode.Trim().ToUpperInvariant();
            batches = batches.Where(batch => batch.RecipeCode == code);
        }
        var total = await batches.CountAsync(cancellationToken);
        var pageOfBatches = await batches.OrderByDescending(batch => batch.CreatedAtUtc).ThenByDescending(batch => batch.Number)
            .Skip(page.Skip).Take(page.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<BatchDto>(pageOfBatches.Select(ToDto).ToList(), total, page.SafePage, page.SafePageSize);
    }

    async Task<BatchDto> IBatchService.GetAsync(Guid batchId, CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Recipes.Read, cancellationToken);
        return ToDto(await LoadBatchAsync(batchId, cancellationToken));
    }

    public Task<BatchDto> StartAsync(Guid batchId, CancellationToken cancellationToken = default)
        => ActAsync(batchId, "started", (batch, now, actor) => batch.Start(now), cancellationToken);

    public Task<BatchDto> WeighIngredientAsync(Guid batchId, Guid ingredientId, WeighIngredientRequest request, CancellationToken cancellationToken = default)
        => ActAsync(batchId, "ingredient weighed", (batch, now, actor) => batch.WeighIngredient(ingredientId, request.ActualQuantity, request.LotNumber, request.DeviationNote), cancellationToken);

    public Task<BatchDto> StartPhaseAsync(Guid batchId, int sequence, CancellationToken cancellationToken = default)
        => ActAsync(batchId, $"phase {sequence} started", (batch, now, actor) => batch.StartPhase(sequence, actor, now), cancellationToken);

    public Task<BatchDto> RecordValueAsync(Guid batchId, int sequence, RecordBatchValueRequest request, CancellationToken cancellationToken = default)
        => ActAsync(batchId, $"phase {sequence}: {request.Parameter} recorded", (batch, now, actor) => batch.RecordValue(sequence, request.Parameter, request.Value, request.DeviationNote, actor, now), cancellationToken);

    public Task<BatchDto> CompletePhaseAsync(Guid batchId, int sequence, CancellationToken cancellationToken = default)
        => ActAsync(batchId, $"phase {sequence} completed", (batch, now, actor) => batch.CompletePhase(sequence, actor, now), cancellationToken);

    public async Task<BatchDto> CompleteAsync(Guid batchId, CompleteBatchRequest request, CancellationToken cancellationToken = default)
    {
        await guard.DemandAsync(Permissions.Recipes.Execute, cancellationToken);
        var batch = await LoadBatchAsync(batchId, cancellationToken);
        // The password is checked first: a wrong password is saved as a failed attempt and must not carry a half-done completion with it.
        var signatureRequest = new SignatureRequest(request.SignaturePassword, request.SignatureComment);
        var isSigned = await recordSigner.VerifyAsync(signatureRequest, signatureOptions.Value.RequireForBatchCompletion, cancellationToken);
        batch.Complete(request.ActualQuantity, request.ProductLotNumber, clock.UtcNow);
        // The signature covers the batch number, the quantity and the product lot that the signer confirms.
        var electronicSignature = isSigned
            ? await recordSigner.SignAsync(
                nameof(Batch),
                batch.Id,
                MES.Domain.Pharmaceutical.SignatureMeaning.Approved,
                $"{batch.Number}|{request.ActualQuantity:0.######}|{request.ProductLotNumber}",
                signatureRequest,
                cancellationToken)
            : null;
        audit.Record(AuditAction.BusinessEvent, nameof(Batch), batch.Id.ToString(), $"Batch {batch.Number}: completed" + (electronicSignature is null ? string.Empty : $" with electronic signature ({electronicSignature.Manifest})"));
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(batch);
    }

    public Task<BatchDto> AbortAsync(Guid batchId, AbortBatchRequest request, CancellationToken cancellationToken = default)
        => ActAsync(batchId, $"aborted: {request.Reason}", (batch, now, actor) => batch.Abort(request.Reason, now), cancellationToken);

    // ---- helpers ----------------------------------------------------------------------------------

    private async Task<BatchDto> ActAsync(Guid batchId, string description, Action<Batch, DateTimeOffset, string> action, CancellationToken cancellationToken)
    {
        await guard.DemandAsync(Permissions.Recipes.Execute, cancellationToken);
        var batch = await LoadBatchAsync(batchId, cancellationToken);
        action(batch, clock.UtcNow, guard.ActorName);
        audit.Record(AuditAction.BusinessEvent, nameof(Batch), batch.Id.ToString(), $"Batch {batch.Number}: {description}");
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(batch);
    }

    private static IQueryable<Recipe> RecipeQuery(IQueryable<Recipe> recipes) =>
        recipes.Include(recipe => recipe.Phases).ThenInclude(phase => phase.Parameters).Include(recipe => recipe.Ingredients);

    private static IQueryable<Batch> BatchQuery(IQueryable<Batch> batches) =>
        batches.Include(batch => batch.Phases).ThenInclude(phase => phase.Values).Include(batch => batch.Ingredients);

    private async Task<Recipe> LoadRecipeAsync(Guid recipeId, CancellationToken cancellationToken) =>
        await RecipeQuery(db.Recipes).FirstOrDefaultAsync(recipe => recipe.Id == recipeId, cancellationToken)
            ?? throw new NotFoundException("Recipe", recipeId);

    private async Task<Batch> LoadBatchAsync(Guid batchId, CancellationToken cancellationToken) =>
        await BatchQuery(db.Batches).FirstOrDefaultAsync(batch => batch.Id == batchId, cancellationToken)
            ?? throw new NotFoundException("Batch", batchId);

    private static RecipeDto ToDto(Recipe recipe) => new(
        recipe.Id, recipe.Code, recipe.Revision, recipe.Name, recipe.ProductMaterialCode, recipe.BatchSize, recipe.UomCode,
        recipe.Status, recipe.ReleasedAtUtc, recipe.ReleasedBy,
        recipe.Phases.OrderBy(phase => phase.Sequence).Select(phase => new RecipePhaseDto(
            phase.Id, phase.Sequence, phase.Name, phase.Instruction,
            phase.Parameters.Select(parameter => new RecipeParameterDto(parameter.Id, parameter.Name, parameter.Unit, parameter.Target, parameter.Minimum, parameter.Maximum, parameter.IsCritical)).ToList())).ToList(),
        recipe.Ingredients.Select(ingredient => new RecipeIngredientDto(ingredient.Id, ingredient.MaterialCode, ingredient.QuantityPerBatch, ingredient.TolerancePercent)).ToList());

    private static BatchDto ToDto(Batch batch) => new(
        batch.Id, batch.Number, batch.RecipeCode, batch.RecipeRevision, batch.ProductMaterialCode, batch.Status,
        batch.PlannedQuantity, batch.ActualQuantity, batch.UomCode, batch.ProductionOrderNumber, batch.ProductLotNumber,
        batch.StartedAtUtc, batch.FinishedAtUtc, batch.DeviationCount, batch.AbortReason,
        batch.Phases.OrderBy(phase => phase.Sequence).Select(phase => new BatchPhaseDto(
            phase.Sequence, phase.Name, phase.Instruction, phase.Status, phase.StartedAtUtc, phase.StartedBy, phase.CompletedAtUtc, phase.CompletedBy,
            phase.Values.Select(value => new BatchValueDto(
                value.Name, value.Unit, value.Target, value.Minimum, value.Maximum, value.IsCritical,
                value.ActualValue, value.InSpecification, value.DeviationNote, value.RecordedBy, value.RecordedAtUtc)).ToList())).ToList(),
        batch.Ingredients.Select(ingredient => new BatchIngredientDto(
            ingredient.Id, ingredient.MaterialCode, ingredient.PlannedQuantity, ingredient.LowerLimit, ingredient.UpperLimit,
            ingredient.ActualQuantity, ingredient.LotNumber, ingredient.DeviationNote)).ToList());
}
