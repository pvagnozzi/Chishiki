// -----------------------------------------------------------------------------
// File:        ConfigurationExtensions.cs
// Author:      Piergiorgio Vagnozzi
// Description: Contains source definitions for ConfigurationExtensions.
// Created:     2026-09-27
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Security;
using Chishiki.Exceptions;
using Chishiki.Web.Server.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Chishiki.Web.Server;

/// <summary>
/// Configuration extensions.
/// </summary>
public static class ConfigurationExtensions
{
    /// <summary>Stores development policy name for this type's operations.</summary>
    private const string DevelopmentPolicyName = "DevelopmentCorsPolicy";
    /// <summary>Stores company email for this type's operations.</summary>
    private const string CompanyEmail = "info@chishiki.com";
    /// <summary>Stores company name for this type's operations.</summary>
    private const string CompanyName = "Chishiki";
#pragma warning disable S1075
    /// <summary>Stores company url for this type's operations.</summary>
    private const string CompanyUrl = "https://www.chishiki.com";
#pragma warning restore S1075

    /// <summary>Adds the web API services and development-only Swagger configuration.</summary>
    /// <param name="services">The services.</param>
    /// <param name="name">The name.</param>
    /// <param name="env">The hosting environment.</param>
    /// <param name="description">The description.</param>
    /// <param name="version">The version.</param>
    /// <returns>The service collection for chaining.</returns>
    // ReSharper disable once UnusedMember.Global
    public static IServiceCollection AddWebApi(
        this IServiceCollection services,
        string name,
        IWebHostEnvironment env,
        string? description = null,
        string version = "v1")
    {
        _ = services
            .AddCorsPolicies()
            .AddEndpointsApiExplorer();
        if (env.IsDevelopment())
        {
            _ = services
                .AddSwaggerGen(o => o.AddOpenInfo(name, description, version).AddJwtBearerSecurity())
                .AddSwagger();

        }
        _ = services.AddHealthChecks();
        return services;
    }

    /// <summary>
    /// Adds the open information.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="name">The name.</param>
    /// <param name="description">The description.</param>
    /// <param name="companyName">Name of the company.</param>
    /// <param name="companyUrl">The company URL.</param>
    /// <param name="companyEmail">The company email.</param>
    /// <param name="termsOfServiceUrl">The terms of service URL.</param>
    /// <param name="version">The version.</param>
    /// <returns></returns>
    // ReSharper disable once MemberCanBePrivate.Global
    public static SwaggerGenOptions AddOpenInfo(this SwaggerGenOptions options,
        string name,
        string? description = null,
        string companyName = CompanyName,
        string companyUrl = CompanyUrl,
        string companyEmail = CompanyEmail,
        string? termsOfServiceUrl = null,
        string version = "v1")
    {
        termsOfServiceUrl ??= companyUrl;
        var companyUri = new Uri(companyUrl);
        var info = new OpenApiInfo
        {
            Version = version,
            Title = $"{companyName} - {name}",
            Description = description ?? name,
            TermsOfService = new Uri(termsOfServiceUrl),
            Contact = new OpenApiContact { Name = "Info", Email = companyEmail, Url = companyUri },
            License = new OpenApiLicense
            {
                Name = $"{companyName} (c) {DateTime.Now.Year} All rights reserved",
                Url = companyUri
            }
        };

        options.SwaggerDoc("v1", info);
        return options;
    }

    /// <summary>
    /// Adds the JWT bearer security.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <returns></returns>
    // ReSharper disable once MemberCanBePrivate.Global
    // ReSharper disable once UnusedMethodReturnValue.Global
    public static SwaggerGenOptions AddJwtBearerSecurity(this SwaggerGenOptions options)
    {
        options.AddSecurityDefinition("Bearer",
            new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "JSON Web Token based security"
            });
        options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecuritySchemeReference("Bearer"),
                []
            }
        });
        return options;
    }

    /// <summary>
    /// Uses the web API.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <param name="routes">The routes.</param>
    /// <returns></returns>
    public static WebApplication UseWebApi(this WebApplication app, Action<IEndpointRouteBuilder> routes)
    {
        _ = app.UseExceptionHandler(exceptionHandlerApp =>
            exceptionHandlerApp.Run(context =>
            {
                var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
                var exception = exceptionHandlerPathFeature?.Error;
                var problem = exception switch
                {
                    SecurityException or UnauthorizedAccessException =>
                            Results.Problem(statusCode: StatusCodes.Status401Unauthorized),
                    NotFoundDomainException => Results.Problem(statusCode: StatusCodes.Status404NotFound,
                        detail: exception.Message),
                    DomainException => Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                        detail: exception.Message),
                    ArgumentNullException => Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                        detail: exception.Message),
                    ArgumentException => Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                        detail: exception.Message),
                    not null => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
                    _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError,
                        detail: "Generic error, contact system administrator")
                };
                return problem.ExecuteAsync(context);
            }));

        _ = app
            .UseRouting()
            .UseAuthentication()
            .UseAuthorization()
            .UseDefaultCors(app.Environment.IsDevelopment())
            .UseEndpoints(routes);

        if (app.Environment.IsDevelopment())
        {
            _ = app.UseSwaggerSupport();
        }

        _ = app.UseHttpsRedirection();
        //.UseHealthChecks("/healthz")
        _ = app
            .UseEndpoints()
            .Use(async (context, next) =>
            {
                var headers = context.Response.Headers;
                headers.Append("X-Frame-Options", "DENY");
                headers.Append("X-Content-Type-Options", "nosniff");
                headers.Append("X-Xss-Protection", "1; mode=block");
                await next();
            });
        return app;
    }

    /// <summary>
    /// Adds the cors policies.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <returns></returns>
    // ReSharper disable once MemberCanBePrivate.Global
    public static IServiceCollection AddCorsPolicies(this IServiceCollection services) =>
        services.AddCors(options =>
            options.AddPolicy(DevelopmentPolicyName,
                builder =>
                    builder
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                ));

    /// <summary>
    /// Adds the web API authentication.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="authorizationConfig"></param>
    /// <param name="authorizationBuilder"></param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    public static IServiceCollection AddWebApiAuthentication(
        this IServiceCollection services,
        AuthorizationConfig authorizationConfig,
        Action<AuthorizationOptions>? authorizationBuilder = null)
    {
        var validate = authorizationConfig.Validate;
        _ = services
            .AddAuthentication()
            .AddJwtBearer(options =>
            {
                options.Authority = authorizationConfig.Authority;
                options.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
                options.TokenValidationParameters.ValidateAudience = validate;
                options.TokenValidationParameters.ValidateIssuer = validate;
                options.TokenValidationParameters.ValidateIssuerSigningKey = validate;
                options.TokenValidationParameters.ValidateLifetime = validate;
                options.IncludeErrorDetails = true;
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                        {
                            context.Response.Headers.Append("Token-Expired", "true");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        return services.AddAuthorization(options =>
        {
            options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser());
            authorizationBuilder?.Invoke(options);
        });
    }

    /// <summary>
    /// Uses the default cors.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <param name="isDevelopment">if set to <c>true</c> [is development].</param>
    /// <returns></returns>
    // ReSharper disable once UnusedMember.Global
    // ReSharper disable once MemberCanBePrivate.Global
    public static IApplicationBuilder UseDefaultCors(this IApplicationBuilder app, bool isDevelopment)
    {
        if (isDevelopment)
        {
            _ = app.UseCors(DevelopmentPolicyName);
        }

        return app;
    }
}
