using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Shared.Events;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading.Tasks;

namespace MembershipService.Services;

public class RabbitMQPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly string _exchangeName = "memberships";
    private static readonly ActivitySource ActivitySource = new("MembershipService");

    public RabbitMQPublisher(ILogger<RabbitMQPublisher> logger)
    {
        _logger = logger;

        // Reading Environment Variables
        var hostname = Environment.GetEnvironmentVariable("RabbitMQ__Host") ?? "rabbitmq";
        var username = Environment.GetEnvironmentVariable("RabbitMQ__UserName") ?? "guest";
        var password = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";

        var factory = new ConnectionFactory()
        {
            HostName = hostname,
            UserName = username,
            Password = password
        };

        try
        {
            // FIX 1: Use CreateConnectionAsync and synchronously wait for the result
            _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();

            // FIX 2: Use CreateChannelAsync and synchronously wait for the result
            _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

            // FIX 3: Use ExchangeDeclareAsync and synchronously wait for the result
            _channel.ExchangeDeclareAsync(
                exchange: _exchangeName,
                type: "topic",
                durable: true).GetAwaiter().GetResult();

            _logger.LogInformation("RabbitMQPublisher connected successfully on exchange: {ExchangeName}", _exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RabbitMQ connection failed at initialization. Throwing exception.");
            throw;
        }
    }

    // This method already uses the correct async pattern (BasicPublishAsync)
    public async Task PublishMembershipPurchasedAsync(MembershipPurchasedEvent evt)
    {
        using var activity = ActivitySource.StartActivity("PublishMembershipEvent", ActivityKind.Producer);
        activity?.SetTag("membership.type", evt.MembershipType);

        var json = JsonSerializer.Serialize(evt);
        var body = Encoding.UTF8.GetBytes(json);

        if (_connection.IsOpen)
        {
            await _channel.BasicPublishAsync(
                exchange: _exchangeName,
                routingKey: "memberships.purchased",
                body: body
            );

            _logger.LogInformation("Published: {json}", json);
        }
    }

    public void Dispose()
    {
        _logger.LogInformation("Disposing RabbitMQPublisher");

        try
        {
            // FIX 4 & 5: Use CloseAsync and synchronously wait for the result
            // CloseAsync is available on IChannel and IConnection in modern versions
            _channel?.CloseAsync().GetAwaiter().GetResult();
            _connection?.CloseAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error disposing RabbitMQ connection: {ex.Message}");
        }
        finally
        {
            // Dispose IChannel/IConnection regardless of success status
            _channel?.Dispose();
            _connection?.Dispose();
        }
    }
}