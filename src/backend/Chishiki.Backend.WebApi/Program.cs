// -----------------------------------------------------------------------------
// File:        Program.cs
// Author:      Piergiorgio Vagnozzi
// Description: ASP.NET Core entry point for the Chishiki Agent Web API.
// Created:     2026-06-28
// Modified:    2026-11-29
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Agent.Core.Extensions;
using Chishiki.Agent.WebApi.Auth;
using Chishiki.Agent.WebApi.Endpoints;
using Chishiki.Agent.WebApi.Hubs;
using Keycloak.AuthServices.Authentication;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("At least one Cors:AllowedOrigins entry must be configured.");
}

// ── Services ──────────────────────────────────────────────────────────────────
var keycloakAuthority = builder.Configuration["Keycloak:Authority"] ?? "http://keycloak:8180";
builder.Services.AddKeycloakWebApiAuthentication(options =>
{
    options.Realm = "chishiki";
    options.AuthServerUrl = keycloakAuthority;
    options.Resource = "chishiki-api";
    options.VerifyTokenAudience = true;
    options.SslRequired = builder.Configuration["Keycloak:SslRequired"] ?? "external";
}, jwtOptions =>
{
    if (builder.Environment.IsDevelopment()
        && Uri.TryCreate(keycloakAuthority, UriKind.Absolute, out var authority)
        && authority.IsLoopback
        && authority.Scheme == Uri.UriSchemeHttp)
    {
        jwtOptions.RequireHttpsMetadata = false;
    }
});
builder.Services.AddAuthorizationBuilder()
    .AddChishikiPolicies();
builder.Services.AddLocalization();
builder.Services.AddChishikiAgent(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

// ── App ───────────────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.MapHub<ChatHub>("/ws/chat");
app.MapAgentEndpoints();
app.MapDefaultEndpoints();

app.Run();
