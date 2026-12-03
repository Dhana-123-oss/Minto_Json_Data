using Microsoft.AspNetCore.SignalR;
using Minto.Api.Features;
using Minto.Application.Common.Abstractions.Realtime;

namespace Minto.Api.Realtime;

public sealed class SignalROrderStatusNotifier(IHubContext<TrackingHub> hub) : IOrderStatusNotifier
{
    public Task NotifyOrderUpdatedAsync(Guid orderId, string status, CancellationToken cancellationToken) =>
        hub.Clients.Group(orderId.ToString()).SendAsync("order.updated", new { orderId, status }, cancellationToken);
}
