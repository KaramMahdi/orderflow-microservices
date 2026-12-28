using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Localization;

/// <summary>The EF Core repository of <see cref="Translation"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class TranslationRepository(OrderFlowDbContext dbContext) : EfRepository<Translation>(dbContext), ITranslationRepository;
