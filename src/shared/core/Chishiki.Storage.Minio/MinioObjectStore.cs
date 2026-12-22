// -----------------------------------------------------------------------------
// File:        MinioObjectStore.cs
// Author:      Piergiorgio Vagnozzi
// Description: Implements scope-isolated S3-compatible object storage using MinIO.
// Created:     2026-12-12
// Modified:    2026-12-12
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace Chishiki.Storage.Minio;

/// <summary>Configures application-owned S3 storage; supply credentials through secrets, not committed configuration.</summary>
public sealed class MinioObjectStoreOptions
{
    /// <summary>Gets or sets the S3 endpoint hostname and optional port, without a URL scheme.</summary>
    public string Endpoint { get; set; } = "localhost:9000";
    /// <summary>Gets or sets the storage access key.</summary>
    public string AccessKey { get; set; } = "";
    /// <summary>Gets or sets the storage secret key.</summary>
    public string SecretKey { get; set; } = "";
    /// <summary>Gets or sets the existing application bucket; the adapter does not create buckets implicitly.</summary>
    public string Bucket { get; set; } = "chishiki-documents";
    /// <summary>Gets or sets whether TLS is required; disable only for trusted local test services.</summary>
    public bool UseSsl { get; set; } = true;
}

/// <summary>Uses hashed scope prefixes to isolate objects while enforcing bounded reads.</summary>
/// <param name="client">The application-owned MinIO client.</param>
/// <param name="options">The storage bucket configuration.</param>
/// <param name="logger">Structured storage boundary diagnostics.</param>
public sealed partial class MinioObjectStore(IMinioClient client, IOptions<MinioObjectStoreOptions> options,
    ILogger<MinioObjectStore> logger) : IObjectStore
{
    /// <inheritdoc />
    public async Task<byte[]> ReadAsync(string scope, string key, int maximumBytes, CancellationToken cancellationToken = default)
    {
        var objectKey = Key(scope, key);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);
        cancellationToken.ThrowIfCancellationRequested();
        byte[]? result = null;
        try
        {
            await client.GetObjectAsync(new GetObjectArgs().WithBucket(options.Value.Bucket).WithObject(objectKey)
                .WithCallbackStream(async (stream, token) =>
                {
                    result = await BoundedStreamReader.ReadAsync(stream, maximumBytes, token).ConfigureAwait(false);
                }), cancellationToken).ConfigureAwait(false);
        }
        catch (global::Minio.Exceptions.ObjectNotFoundException exception)
        {
            throw new FileNotFoundException("The scoped storage object does not exist.", exception);
        }
        return result ?? throw new InvalidDataException("Storage returned no object stream.");
    }

    /// <inheritdoc />
    public async Task WriteAsync(string scope, string key, ReadOnlyMemory<byte> content, string contentType,
        CancellationToken cancellationToken = default)
    {
        var objectKey = Key(scope, key);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = new MemoryStream(content.ToArray(), writable: false);
        await client.PutObjectAsync(new PutObjectArgs().WithBucket(options.Value.Bucket).WithObject(objectKey)
            .WithStreamData(stream).WithObjectSize(content.Length).WithContentType(contentType), cancellationToken).ConfigureAwait(false);
        ObjectWritten(logger, content.Length);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string scope, string key, CancellationToken cancellationToken = default)
    {
        var objectKey = Key(scope, key);
        cancellationToken.ThrowIfCancellationRequested();
        return client.RemoveObjectAsync(new RemoveObjectArgs().WithBucket(options.Value.Bucket).WithObject(objectKey), cancellationToken);
    }

    /// <inheritdoc />
    public Task<string> GetDownloadUrlAsync(string scope, string key, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var objectKey = Key(scope, key);
        cancellationToken.ThrowIfCancellationRequested();
        if (lifetime.TotalSeconds is < 1 or > 604800)
            throw new ArgumentOutOfRangeException(nameof(lifetime));
        return client.PresignedGetObjectAsync(new PresignedGetObjectArgs().WithBucket(options.Value.Bucket)
            .WithObject(objectKey).WithExpiry((int)lifetime.TotalSeconds));
    }

    /// <summary>Builds the physical S3 key from an authorized logical scope and a validated relative path.</summary>
    /// <param name="scope">The logical isolation scope.</param>
    /// <param name="key">The relative object path.</param>
    /// <returns>The scope-prefixed S3 key.</returns>
    public static string Key(string scope, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        ObjectStoreIdentity.ValidateKey(key);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(scope))) + "/" + key;
    }

    /// <summary>Logs acknowledged uploads without exposing object names or credentials.</summary>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Stored object containing {ByteCount} bytes")]
    private static partial void ObjectWritten(ILogger logger, int byteCount);
}

/// <summary>Registers application-owned S3-compatible object storage.</summary>
public static class MinioObjectStoreServiceCollectionExtensions
{
    /// <summary>Binds validated storage settings and registers the client and adapter as singletons.</summary>
    /// <param name="services">The application service collection.</param>
    /// <param name="configuration">The ObjectStorage configuration section.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddMinioObjectStore(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<MinioObjectStoreOptions>().Bind(configuration)
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.Endpoint) && !string.IsNullOrWhiteSpace(settings.Bucket)
                && !string.IsNullOrWhiteSpace(settings.AccessKey) && !string.IsNullOrWhiteSpace(settings.SecretKey),
                "ObjectStorage requires endpoint, bucket and credentials.").ValidateOnStart();
        services.AddSingleton<IMinioClient>(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<MinioObjectStoreOptions>>().Value;
            return new MinioClient().WithEndpoint(settings.Endpoint).WithCredentials(settings.AccessKey, settings.SecretKey)
                .WithSSL(settings.UseSsl).Build();
        });
        services.AddSingleton<IObjectStore, MinioObjectStore>();
        return services;
    }
}
