// -----------------------------------------------------------------------------
// File:        AuthPolicies.cs
// Author:      Piergiorgio Vagnozzi
// Description: Defines Keycloak-backed authorization policy names and registration for the Agent WebApi.
// Created:     2026-07-20
// Modified:    2026-07-20
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Microsoft.AspNetCore.Authorization;

namespace Chishiki.Agent.WebApi.Auth;

/// <summary>Defines authorization policy name constants and their Keycloak role mappings.</summary>
public static class AuthPolicies
{
    #region Policy Name Constants

    /// <summary>Policy name that requires the <c>admin</c> Keycloak role.</summary>
    public const string Admin = "admin";

    /// <summary>Policy name that requires the <c>user</c> or <c>admin</c> Keycloak role.</summary>
    public const string User = "user";

    /// <summary>Policy name that requires the <c>agent-operator</c> or <c>admin</c> Keycloak role.</summary>
    public const string AgentOperator = "agent-operator";

    /// <summary>Policy name that requires the <c>plugin-developer</c> or <c>admin</c> Keycloak role.</summary>
    public const string PluginDeveloper = "plugin-developer";

    /// <summary>Policy name that requires the <c>readonly</c>, <c>user</c>, or <c>admin</c> Keycloak role.</summary>
    public const string ReadOnly = "readonly";

    #endregion

    #region Registration

    /// <summary>Registers all Chishiki Keycloak-backed authorization policies on the given builder.</summary>
    /// <param name="builder">The <see cref="AuthorizationBuilder"/> to configure.</param>
    /// <returns>The same <see cref="AuthorizationBuilder"/> for chaining.</returns>
    public static AuthorizationBuilder AddChishikiPolicies(this AuthorizationBuilder builder)
    {
        _ = builder.AddPolicy(Admin, p => p.RequireRole("admin"));
        _ = builder.AddPolicy(User, p => p.RequireRole("user", "admin"));
        _ = builder.AddPolicy(AgentOperator, p => p.RequireRole("agent-operator", "admin"));
        _ = builder.AddPolicy(PluginDeveloper, p => p.RequireRole("plugin-developer", "admin"));
        _ = builder.AddPolicy(ReadOnly, p => p.RequireRole("readonly", "user", "admin"));
        return builder;
    }

    #endregion
}
