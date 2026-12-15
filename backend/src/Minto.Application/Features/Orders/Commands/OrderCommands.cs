using MediatR;
using Minto.Domain;

namespace Minto.Application.Features.Orders.Commands;

public sealed record CreateOrderItem(Guid ProductId, int Quantity);
public sealed record CreateOrderCommand(string Address, string PaymentMethod, List<CreateOrderItem> Lines, string? CouponCode, string CustomerId, string? IdempotencyKey, string? StoreId = null, DateTimeOffset? ScheduledFor = null, decimal WalletApplied = 0, decimal DistanceKm = 0) : IRequest<Order>;
public sealed record TransitionOrderCommand(Guid Id, OrderStatus Status, string ActorId, string? PickupCode, string? Note = null) : IRequest<Order>;
