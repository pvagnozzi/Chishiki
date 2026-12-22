# See https://aka.ms/customizecontainer for information about customizing the debug container and how Visual Studio uses this Dockerfile.

# Visual Studio uses this stage for fast-mode debugging.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app


# Build the service project.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/mcp/Chishiki.MCP.Host/Chishiki.MCP.Host.csproj", "src/mcp/Chishiki.MCP.Host/"]
RUN dotnet restore "./src/mcp/Chishiki.MCP.Host/Chishiki.MCP.Host.csproj"
COPY . .
WORKDIR "/src/src/mcp/Chishiki.MCP.Host"
RUN dotnet build "./Chishiki.MCP.Host.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish the service project for the final image.
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Chishiki.MCP.Host.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Run the published service in production or Visual Studio regular mode.
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Chishiki.MCP.Host.dll"]
