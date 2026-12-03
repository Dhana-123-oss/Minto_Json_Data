namespace Minto.Application.Common.Abstractions.Realtime;

/// <summary>Publishes order-status updates without coupling application handlers to SignalR.</summary>
public interface IOrderStatusNotifier
{
    Task NotifyOrderUpdatedAsync(Guid orderId, string status, CancellationToken cancellationToken);
}
