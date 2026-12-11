using System.ComponentModel.DataAnnotations;

namespace LearnForge.Api.Contracts.Marketplace;

public sealed record RatingRequest([property: Range(1, 5)] int Stars);
