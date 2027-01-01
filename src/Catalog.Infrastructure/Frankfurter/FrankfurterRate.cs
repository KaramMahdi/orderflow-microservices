namespace Catalog.Infrastructure.Frankfurter;

/// <summary>The part of an answer that we read: how much of <paramref name="Quote"/> one unit of the base is worth.</summary>
internal sealed record FrankfurterRate(string Quote, decimal Rate);
