using MediatR;
using EkubCircle.Application.DTOs.Messages;

namespace EkubCircle.Application.Queries.Messages;

public record GetCircleMessagesQuery(int CircleId, int UserId) : IRequest<List<CircleMessageDto>>;
