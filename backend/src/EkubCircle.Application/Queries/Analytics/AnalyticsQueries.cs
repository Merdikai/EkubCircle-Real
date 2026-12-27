using MediatR;
using EkubCircle.Application.DTOs.Analytics;

namespace EkubCircle.Application.Queries.Analytics;

public record GetAnalyticsOverviewQuery(int UserId) : IRequest<AnalyticsOverviewDto>;
