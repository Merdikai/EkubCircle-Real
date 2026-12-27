using MediatR;
using EkubCircle.Application.DTOs.Circles;

namespace EkubCircle.Application.Queries.Circles;

public record DiscoverCirclesQuery(int UserId, string? Category = null, string? Search = null) : IRequest<List<CircleDto>>;
