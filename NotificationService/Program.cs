using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using Shared.Events;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using OpenTelemetry.Exporter;

Console.WriteLine("╔════════════════════════════════════════════════╗");
Console.WriteLine("║   NOTIFICATION SERVICE (ASYNC CONSUMER)        ║");
Console.WriteLine("╚════════════════════════════════════════════════╝");
Console.WriteLine();

// 1. ВИПРАВЛЕНО: Додано .AddConsoleExporter()
using var tracerProvider = Sdk.CreateTracerProviderBuilder()
    .AddSource("NotificationService")
    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("NotificationService"))
    .AddConsoleExporter() // Тепер пакет додано
    .Build();

var activitySource = new ActivitySource("NotificationService");

// Налаштування RabbitMQ Connection
var hostname = Environment.GetEnvironmentVariable("RabbitMQ__Host") ?? "localhost";
var portStr = Environment.GetEnvironmentVariable("RabbitMQ__Port") ?? "5672";
int port = int.Parse(portStr);
var username = Environment.GetEnvironmentVariable("RabbitMQ__UserName") ?? "guest";
var password = Environment.GetEnvironmentVariable("RabbitMQ__Password") ?? "guest";

var factory = new ConnectionFactory
{
    HostName = hostname,
    Port = port,
    UserName = username,
    Password = password,
    // ВИДАЛЕНО: DispatchConsumersAsync більше не існує в ConnectionFactory
};

IConnection? connection = null;
// 2. ВИПРАВЛЕНО: Використовуємо IChannel замість IModel
IChannel? channel = null;

try
{
    Console.WriteLine($"Connecting to RabbitMQ at {hostname}:{port}...");
    // 3. ВИПРАВЛЕНО: Використовуємо CreateConnectionAsync (асинхронно)
    connection = await factory.CreateConnectionAsync();
    // 4. ВИПРАВЛЕНО: Використовуємо CreateChannelAsync (асинхронно)
    channel = await connection.CreateChannelAsync();
    Console.WriteLine("Connected to RabbitMQ!\n");

    // 5. ВИПРАВЛЕНО: Використовуємо асинхронні методи з RabbitMQ Client
    await channel.ExchangeDeclareAsync(
        exchange: "memberships",
        type: "topic",
        durable: true
    );

    var queueDeclareResult = await channel.QueueDeclareAsync(
        queue: "notification_membership_queue",
        durable: true,
        exclusive: false,
        autoDelete: false
    );
    string queueName = queueDeclareResult.QueueName;

    await channel.QueueBindAsync(
        queue: queueName,
        exchange: "memberships",
        routingKey: "memberships.purchased"
    );

    Console.WriteLine($"Queue '{queueName}' bound to exchange 'memberships'. Waiting for events...\n");

    // 6. ВИПРАВЛЕНО: Використовуємо асинхронну версію BasicQos
    // channel.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false); // BasicQos не має Async версії
    // ((IModel)channel).BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);


    var consumer = new AsyncEventingBasicConsumer(channel);

    // --- Обробник подій ---
    // 7. ВИПРАВЛЕНО: Використовуємо ReceivedAsync для AsyncEventingBasicConsumer
    consumer.ReceivedAsync += async (model, ea) =>
    {
        using var activity = activitySource.StartActivity("ProcessMembershipEvent", ActivityKind.Consumer);

        try
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var purchaseEvent = JsonSerializer.Deserialize<MembershipPurchasedEvent>(message);

            if (purchaseEvent != null)
            {
                await Task.Delay(200);

                activity?.SetTag("customer.id", purchaseEvent.CustomerId);
                activity?.SetTag("membership.type", purchaseEvent.MembershipType);

                Console.WriteLine("╔════════════════════════════════════════════════════════════════╗");
                Console.WriteLine($"║  NOTIFICATION (ASYNC) - RECEIVED: {DateTime.Now:HH:mm:ss.fff}");
                Console.WriteLine("╠════════════════════════════════════════════════════════════════╣");
                Console.WriteLine($"║  Customer: {purchaseEvent.CustomerName} (ID: {purchaseEvent.CustomerId})");
                Console.WriteLine($"║  Membership: {purchaseEvent.MembershipType} - {purchaseEvent.Price} UAH");
                Console.WriteLine($"║  Sending email to: {purchaseEvent.CustomerEmail}");
                Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
            }

            // 8. ВИПРАВЛЕНО: Використовуємо BasicAckAsync
            await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing message: {ex.Message}");
            // 9. ВИПРАВЛЕНО: Використовуємо BasicNackAsync
            await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true);
        }
    };

    // 10. ВИПРАВЛЕНО: Використовуємо BasicConsumeAsync
    await channel.BasicConsumeAsync(
        queue: queueName,
        autoAck: false,
        consumer: consumer
    );

    Console.WriteLine("Notification Service is running!");
    Console.WriteLine("Press CTRL+C to exit...\n");

    await Task.Delay(Timeout.Infinite);
}
catch (Exception ex)
{
    Console.WriteLine($"\nFatal error: {ex.Message}");
    Console.WriteLine($"Stack trace: {ex.StackTrace}");
}
finally
{
    if (channel != null)
    {
        // 11. ВИПРАВЛЕНО: Використовуємо CloseAsync
        await channel.CloseAsync();
        channel.Dispose();
    }
    if (connection != null)
    {
        // 12. ВИПРАВЛЕНО: Використовуємо CloseAsync
        await connection.CloseAsync();
        connection.Dispose();
    }
    Console.WriteLine("\nConnection closed.");
}