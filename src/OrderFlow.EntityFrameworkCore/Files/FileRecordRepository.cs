using OrderFlow.Domain.Files;
using OrderFlow.EntityFrameworkCore.Repositories;

namespace OrderFlow.EntityFrameworkCore.Files;

/// <summary>The EF Core repository of <see cref="FileRecord"/>.</summary>
/// <param name="dbContext">The database context.</param>
public sealed class FileRecordRepository(OrderFlowDbContext dbContext) : EfRepository<FileRecord>(dbContext), IFileRecordRepository;
