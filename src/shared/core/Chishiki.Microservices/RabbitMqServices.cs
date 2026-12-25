// -----------------------------------------------------------------------------
// File:        RabbitMqServices.cs
// Author:      Piergiorgio Vagnozzi
// Description: Reliable RabbitMQ registration and PostgreSQL outbox foundation.
// Created:     2026-12-20
// Modified:    2026-12-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chishiki.Microservices;

/// <summary>Configures broker identity and bounded consumer capacity.</summary>
public sealed class RabbitMqOptions
{
    /// <summary>Gets or sets the broker address; use amqps outside trusted development networks.</summary>
    public required Uri Address { get; set; }
    /// <summary>Gets or sets the configured broker user.</summary>
    public required string Username { get; set; }
    /// <summary>Gets or sets the broker password supplied by a secret provider.</summary>
    public required string Password { get; set; }
    /// <summary>Gets or sets the stable service-specific endpoint prefix.</summary>
    public string EndpointPrefix { get; set; } = "chishiki";
    /// <summary>Gets or sets maximum concurrent deliveries per endpoint.</summary>
    public int Concurrency { get; set; } = 4;
}

/// <summary>Provides reliable messaging registration with durable PostgreSQL inbox/outbox storage.</summary>
public static class RabbitMqServices
{
    /// <summary>Registers the broker, endpoint isolation, delayed scheduling and transactional inbox/outbox.</summary>
    /// <typeparam name="TContext">Context containing the MassTransit inbox and outbox entities.</typeparam>
    /// <param name="services">The application services.</param>
    /// <param name="options">Broker credentials and capacity.</param>
    /// <param name="register">Consumer and saga registrations.</param>
    /// <returns>The same service collection.</returns>
    /// <exception cref="ArgumentException">Broker address or capacity is invalid.</exception>
    public static IServiceCollection AddRabbitMqMicroservices<TContext>(this IServiceCollection services,
        RabbitMqOptions options, Action<IBusRegistrationConfigurator> register) where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Address.Scheme is not ("amqp" or "amqps") || options.Concurrency is < 1 or > 64
            || string.IsNullOrWhiteSpace(options.EndpointPrefix) || !string.IsNullOrEmpty(options.Address.UserInfo)
            || string.IsNullOrWhiteSpace(options.Username) || string.IsNullOrWhiteSpace(options.Password))
        {
            throw new ArgumentException("Invalid broker address, endpoint prefix or concurrency.", nameof(options));
        }

        _ = services.AddMassTransit(bus =>
        {
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(options.EndpointPrefix, false));
            bus.AddDelayedMessageScheduler();
            bus.AddEntityFrameworkOutbox<TContext>(outbox =>
            {
                _ = outbox.UsePostgres();
                outbox.UseBusOutbox();
                outbox.DuplicateDetectionWindow = TimeSpan.FromDays(7);
            });
            register(bus);
            bus.AddConfigureEndpointsCallback((context, _, endpoint) =>
            {
                endpoint.ConcurrentMessageLimit = options.Concurrency;
                endpoint.PrefetchCount = (ushort)options.Concurrency;
                endpoint.UseDelayedRedelivery(retry => retry.SetRetryPolicy(_ => new ProviderRetryPolicy()));
                endpoint.UseEntityFrameworkOutbox<TContext>(context);
            });
            bus.UsingRabbitMq((context, transport) =>
            {
                transport.Host(options.Address, host =>
                {
                    host.Username(options.Username);
                    host.Password(options.Password);
                });
                transport.UseDelayedMessageScheduler();
                transport.ConfigureEndpoints(context);
            });
        });
        _ = services.AddOptions<MassTransitHostOptions>().Configure(options =>
        {
            options.WaitUntilStarted = true;
            options.StartTimeout = TimeSpan.FromSeconds(60);
            options.StopTimeout = TimeSpan.FromSeconds(60);
        });
        return services;
    }

    /// <summary>Adds the framework inbox and outbox entities to a service-owned database model.</summary>
    /// <param name="model">The model being configured.</param>
    public static void AddMicroserviceOutbox(this ModelBuilder model)
    {
        model.AddInboxStateEntity();
        model.AddOutboxMessageEntity();
        model.AddOutboxStateEntity();
    }
}
