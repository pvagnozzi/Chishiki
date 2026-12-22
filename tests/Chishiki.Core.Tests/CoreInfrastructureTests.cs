// -----------------------------------------------------------------------------
// File:        CoreInfrastructureTests.cs
// Author:      Piergiorgio Vagnozzi
// Description: Covers disposable, reflection-constructor, resource, dictionary, and exception helpers in Chishiki.Core.
// Created:     2026-06-10
// Modified:    2026-10-18
// -----------------------------------------------------------------------------
// Copyright (c) Piergiorgio Vagnozzi. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.
// -----------------------------------------------------------------------------

using Chishiki.Configuration;
using Chishiki.Exceptions;
using Chishiki.Reflection;
using Chishiki.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NUnit.Framework;

namespace Chishiki.Core.Tests;

/// <summary>Provides focused tests for core infrastructure helpers and base classes.</summary>
[TestFixture]
public sealed class CoreInfrastructureTests
{
    /// <summary>Verifies that dictionary get value returns stored value or provided default.</summary>
    [Test]
    public void DictionaryGetValueReturnsStoredValueOrProvidedDefault()
    {
        IDictionary<string, string> dictionary = new Dictionary<string, string>
        {
            ["present"] = "value",
        };

        Assert.Multiple(() =>
        {
            Assert.That(dictionary.GetValue("present", "fallback"), Is.EqualTo("value"));
            Assert.That(dictionary.GetValue("missing", "fallback"), Is.EqualTo("fallback"));
            Assert.That(dictionary.GetValue("missing"), Is.EqualTo(string.Empty));
        });
    }

    /// <summary>Verifies that claim helpers create dictionary and add missing claim types.</summary>
    [Test]
    public void ClaimHelpersCreateDictionaryAndAddMissingClaimTypes()
    {
        var claims = new List<System.Security.Claims.Claim>
        {
            new(System.Security.Claims.ClaimTypes.Name, "Ada"),
        };

        var added = claims.AddMissing(new(System.Security.Claims.ClaimTypes.Role, "Admin"));
        var dictionary = added.ToDictionary();

        Assert.Multiple(() =>
        {
            Assert.That(added, Is.Not.SameAs(claims));
            Assert.That(dictionary[System.Security.Claims.ClaimTypes.Name], Is.EqualTo("Ada"));
            Assert.That(dictionary[System.Security.Claims.ClaimTypes.Role], Is.EqualTo("Admin"));
        });
    }

    /// <summary>Verifies that stream extensions round trip text through bytes and memory stream.</summary>
    [Test]
    public void StreamExtensionsRoundTripTextThroughBytesAndMemoryStream()
    {
        var bytes = "hello".AsBytes(System.Text.Encoding.UTF8);
        using var stream = new MemoryStream(bytes);

        Assert.Multiple(() =>
        {
            Assert.That(bytes.AsString(System.Text.Encoding.UTF8), Is.EqualTo("hello"));
            Assert.That(stream.AsString(System.Text.Encoding.UTF8), Is.EqualTo("hello"));
        });
    }

    /// <summary>Verifies that domain and configuration exceptions preserve supplied state.</summary>
    [Test]
    public void DomainAndConfigurationExceptionsPreserveSuppliedState()
    {
        var correlationId = Guid.NewGuid();
        var innerException = new InvalidOperationException("boom");

        var domainException = new DomainException("domain failure", correlationId, innerException);
        var notFoundException = new NotFoundDomainException("missing", correlationId, innerException);
        var configurationException = new ConfigurationException("configuration failure", innerException);

        Assert.Multiple(() =>
        {
            Assert.That(domainException.Message, Is.EqualTo("domain failure"));
            Assert.That(domainException.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(domainException.InnerException, Is.SameAs(innerException));
            Assert.That(notFoundException.Message, Is.EqualTo("missing"));
            Assert.That(notFoundException.CorrelationId, Is.EqualTo(correlationId));
            Assert.That(notFoundException.InnerException, Is.SameAs(innerException));
            Assert.That(configurationException.Message, Is.EqualTo("configuration failure"));
            Assert.That(configurationException.InnerException, Is.SameAs(innerException));
        });
    }

    /// <summary>Verifies that deep copy creates independent clone.</summary>
    [Test]
    public void DeepCopyCreatesIndependentClone()
    {
        var original = new DeepCopyModel
        {
            Name = "Ada",
            Tags = ["math", "logic"],
        };

        var copy = original.DeepCopy();
        copy.Tags.Add("poetry");

        Assert.Multiple(() =>
        {
            Assert.That(copy, Is.Not.SameAs(original));
            Assert.That(copy.Name, Is.EqualTo(original.Name));
            Assert.That(original.Tags, Is.EqualTo(["math", "logic"]));
            Assert.That(copy.Tags, Is.EqualTo(["math", "logic", "poetry"]));
        });
    }

    /// <summary>Verifies that async disposable dispose async invokes managed cleanup once and sets disposed state.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task AsyncDisposableDisposeAsyncInvokesManagedCleanupOnceAndSetsDisposedState()
    {
        var sut = new TestAsyncDisposable();

        await sut.DisposeAsync();
        await sut.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.IsDisposedForTest, Is.True);
            Assert.That(() => sut.EnsureNotDisposed(), Throws.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>Verifies that async disposable cleanup propagates failures and still marks the object disposed.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task AsyncDisposableDisposeAsyncPropagatesManagedCleanupExceptionsAndMarksDisposed()
    {
        var sut = new TestAsyncDisposable(throwOnManagedDispose: true);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () => await sut.DisposeAsync());

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("managed failure"));
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.IsDisposedForTest, Is.True);
        });
    }

    /// <summary>Verifies that async disposable dispose core false invokes unmanaged cleanup path.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task AsyncDisposableDisposeCoreFalseInvokesUnmanagedCleanupPath()
    {
        var sut = new TestAsyncDisposable();

        await sut.InvokeDisposeCoreAsync(disposing: false);

        Assert.Multiple(() =>
        {
            Assert.That(sut.UnmanagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(0));
            Assert.That(sut.IsDisposedForTest, Is.True);
        });
    }

    /// <summary>Verifies that default async disposable dispose core covers base managed and unmanaged implementations.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task DefaultAsyncDisposableDisposeCoreCoversBaseManagedAndUnmanagedImplementations()
    {
        var managed = new DefaultAsyncDisposable();
        await managed.InvokeDisposeCoreAsync(disposing: true);

        var unmanaged = new DefaultAsyncDisposable();
        await unmanaged.InvokeDisposeCoreAsync(disposing: false);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var canceled = new DefaultAsyncDisposable();
        await canceled.InvokeDisposeCoreAsync(disposing: true, cts.Token);

        Assert.Multiple(() =>
        {
            Assert.That(managed.IsDisposedForTest, Is.True);
            Assert.That(unmanaged.IsDisposedForTest, Is.True);
            Assert.That(canceled.IsDisposedForTest, Is.True);
        });
    }

    /// <summary>Verifies that disposable dispose invokes managed cleanup once and sets disposed state.</summary>
    [Test]
    public void DisposableDisposeInvokesManagedCleanupOnceAndSetsDisposedState()
    {
        var sut = new TestDisposable();

        ((IDisposable)sut).Dispose();
        ((IDisposable)sut).Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.DisposedValueForTest, Is.True);
            Assert.That(() => sut.EnsureNotDisposed(), Throws.TypeOf<ObjectDisposedException>());
        });
    }

    /// <summary>Verifies that disposable cleanup propagates failures and still marks the object disposed.</summary>
    [Test]
    public void DisposableDisposePropagatesManagedCleanupExceptionsAndMarksDisposed()
    {
        var sut = new TestDisposable(throwOnManagedDispose: true);

        var exception = Assert.Throws<InvalidOperationException>(() => ((IDisposable)sut).Dispose());

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("managed failure"));
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.DisposedValueForTest, Is.True);
        });
    }

    /// <summary>Verifies that disposable dispose core false invokes unmanaged cleanup path.</summary>
    [Test]
    public void DisposableDisposeCoreFalseInvokesUnmanagedCleanupPath()
    {
        var sut = new TestDisposable();

        sut.InvokeDisposeCore(disposing: false);

        Assert.Multiple(() =>
        {
            Assert.That(sut.UnmanagedDisposeCallCount, Is.EqualTo(1));
            Assert.That(sut.ManagedDisposeCallCount, Is.EqualTo(0));
            Assert.That(sut.DisposedValueForTest, Is.True);
        });
    }

    /// <summary>Verifies that default disposable dispose core covers base managed and unmanaged implementations.</summary>
    [Test]
    public void DefaultDisposableDisposeCoreCoversBaseManagedAndUnmanagedImplementations()
    {
        var managed = new DefaultDisposable();
        managed.InvokeDisposeCore(disposing: true);

        var unmanaged = new DefaultDisposable();
        unmanaged.InvokeDisposeCore(disposing: false);

        Assert.Multiple(() =>
        {
            Assert.That(managed.DisposedValueForTest, Is.True);
            Assert.That(unmanaged.DisposedValueForTest, Is.True);
        });
    }

    /// <summary>Verifies that service implements service contract and exposes logger.</summary>
    [Test]
    public void ServiceImplementsServiceContractAndExposesLogger()
    {
        IService service = new TestService();

        Assert.Multiple(() =>
        {
            Assert.That(service, Is.InstanceOf<IAsyncDisposable>());
            Assert.That(service.Logger, Is.Not.Null);
        });
    }

    /// <summary>Verifies that constructor helpers create instances for arity one to five.</summary>
    [Test]
    public void ConstructorHelpersCreateInstancesForArityOneToFive()
    {
        var one = new Constructor<string, OneArgModel>().Create("Ada");
        var two = new Constructor<string, int, TwoArgModel>().Create("Ada", 42);
        var three = new Constructor<string, int, bool, ThreeArgModel>().Create("Ada", 42, true);
        var four = new Constructor<string, int, bool, double, FourArgModel>().Create("Ada", 42, true, 3.14d);
        var five = new Constructor<string, int, bool, double, long, FiveArgModel>().Create("Ada", 42, true, 3.14d, 7L);

        Assert.Multiple(() =>
        {
            Assert.That(one.Name, Is.EqualTo("Ada"));
            Assert.That(two.Age, Is.EqualTo(42));
            Assert.That(three.Enabled, Is.True);
            Assert.That(four.Score, Is.EqualTo(3.14d));
            Assert.That(five.Count, Is.EqualTo(7L));
        });
    }

    /// <summary>Verifies that constructor helpers throw when matching constructor is missing.</summary>
    [Test]
    public void ConstructorHelpersThrowWhenMatchingConstructorIsMissing()
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => new Constructor<string, MissingOneArgModel>(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Constructor<string, int, MissingTwoArgModel>(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Constructor<string, int, bool, MissingThreeArgModel>(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Constructor<string, int, bool, double, MissingFourArgModel>(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => new Constructor<string, int, bool, double, long, MissingFiveArgModel>(), Throws.TypeOf<InvalidOperationException>());
        });
    }

    /// <summary>Verifies that reflection get types implementing returns matching types.</summary>
    [Test]
    public void ReflectionGetTypesImplementingReturnsMatchingTypes()
    {
        var assembly = typeof(CoreInfrastructureTests).Assembly;

        var genericMatches = assembly.GetTypesImplementing<ITestContract>();
#pragma warning disable CA2263 // Prefer generic overload - Testing non-generic overload behavior is the purpose of this test
        var runtimeMatches = assembly.GetTypesImplementing(typeof(ITestContract));
#pragma warning restore CA2263

        Assert.Multiple(() =>
        {
            Assert.That(genericMatches, Does.Contain(typeof(TestContractImplementation)));
            Assert.That(runtimeMatches, Does.Contain(typeof(TestContractImplementation)));
            Assert.That(typeof(TestContractImplementation).Implements(typeof(ITestContract)), Is.True);
        });
    }

    /// <summary>Verifies that resource extensions list resources and read embedded resource text.</summary>
    [Test]
    public void ResourceExtensionsListResourcesAndReadEmbeddedResourceText()
    {
        var assembly = typeof(CoreInfrastructureTests).Assembly;
        var expectedResourceName = "Chishiki.Core.Tests.Resources.SampleResource.txt";

        var resources = assembly.ListResources("Chishiki.Core.Tests.Resources");
        var content = assembly.GetResourceText(expectedResourceName);

        Assert.Multiple(() =>
        {
            Assert.That(resources, Does.Contain(expectedResourceName));
            Assert.That(content.Trim(), Is.EqualTo("sample-resource-content"));
        });
    }

    /// <summary>Verifies that resource extensions get resource text when missing throws.</summary>
    [Test]
    public void ResourceExtensionsGetResourceTextWhenMissingThrows()
    {
        var assembly = typeof(CoreInfrastructureTests).Assembly;

        Assert.That(
            () => assembly.GetResourceText("missing.resource"),
            Throws.TypeOf<FileNotFoundException>());
    }

    /// <summary>Verifies that pretty print json formats compact json.</summary>
    [Test]
    public void PrettyPrintJsonFormatsCompactJson()
    {
#pragma warning disable JSON002 // Rilevata probabile stringa JSON
        var result = "{\"name\":\"Ada\",\"age\":42}".PrettyPrintJson();
#pragma warning restore JSON002 // Rilevata probabile stringa JSON

        Assert.That(result, Does.Contain(Environment.NewLine));
        Assert.That(result, Does.Contain("  \"name\": \"Ada\""));
    }

    /// <summary>Verifies that colored console writers write expected text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="color">The color.</param>
    [Test]
    [TestCase("hello", ConsoleColor.Cyan)]
    [TestCase("green", ConsoleColor.Green)]
    [TestCase("red", ConsoleColor.Red)]
    [TestCase("yellow", ConsoleColor.Yellow)]
    public void ColoredConsoleWritersWriteExpectedText(string text, ConsoleColor color)
    {
        using var writer = new StringWriter();
        var originalOut = Console.Out;
        var originalColor = Console.ForegroundColor;

        try
        {
            Console.SetOut(writer);

            switch (color)
            {
                case ConsoleColor.Green:
                    text.GreenWriteLine();
                    break;
                case ConsoleColor.Red:
                    text.RedWriteLine();
                    break;
                case ConsoleColor.Yellow:
                    text.YellowWriteLine();
                    break;
                case ConsoleColor.Black:
                    break;
                case ConsoleColor.DarkBlue:
                    break;
                case ConsoleColor.DarkGreen:
                    break;
                case ConsoleColor.DarkCyan:
                    break;
                case ConsoleColor.DarkRed:
                    break;
                case ConsoleColor.DarkMagenta:
                    break;
                case ConsoleColor.DarkYellow:
                    break;
                case ConsoleColor.Gray:
                    break;
                case ConsoleColor.DarkGray:
                    break;
                case ConsoleColor.Blue:
                    break;
                case ConsoleColor.Cyan:
                    text.ColoredWriteLine(color);
                    break;
                case ConsoleColor.Magenta:
                    break;
                case ConsoleColor.White:
                    break;
                default:
                    text.ColoredWriteLine(color);
                    break;
            }
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.ForegroundColor = originalColor;
        }

        Assert.That(writer.ToString(), Is.EqualTo($"{text}{Environment.NewLine}"));
    }

    /// <summary>Provides test support for deep copy model.</summary>
    private sealed class DeepCopyModel
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>Gets or sets the tags.</summary>
        public List<string> Tags { get; init; } = [];
    }

    /// <summary>Provides test support for test service.</summary>
    private sealed class TestService(ILogger? logger = null) : Service(logger ?? NullLogger.Instance);

    /// <summary>Provides test support for test async disposable.</summary>
    private sealed class TestAsyncDisposable(bool throwOnManagedDispose = false) : AsyncDisposable()
    {
        /// <summary>Gets or sets the managed dispose call count.</summary>
        public int ManagedDisposeCallCount { get; private set; }

        /// <summary>Gets or sets the unmanaged dispose call count.</summary>
        public int UnmanagedDisposeCallCount { get; private set; }

        /// <summary>Gets a value indicating whether disposed for test.</summary>
        public bool IsDisposedForTest => IsDisposed;

        /// <summary>Performs ensure not disposed.</summary>
        public void EnsureNotDisposed() => CheckDisposed();

        /// <summary>Performs invoke dispose core async.</summary>
        /// <param name="disposing">The disposing.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public ValueTask InvokeDisposeCoreAsync(bool disposing, CancellationToken cancellationToken = default) => DisposeAsync(disposing, cancellationToken);

        /// <summary>Disposes managed async.</summary>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        protected override ValueTask DisposeManagedAsync(CancellationToken cancellationToken = default)
        {
            ManagedDisposeCallCount++;
            cancellationToken.ThrowIfCancellationRequested();
            return throwOnManagedDispose ? throw new InvalidOperationException("managed failure") : ValueTask.CompletedTask;
        }

        /// <summary>Disposes unmanaged.</summary>
        protected override void DisposeUnmanaged() => UnmanagedDisposeCallCount++;
    }

    /// <summary>Provides test support for test disposable.</summary>
    private sealed class TestDisposable(bool throwOnManagedDispose = false) : Disposable()
    {
        /// <summary>Gets or sets the managed dispose call count.</summary>
        public int ManagedDisposeCallCount { get; private set; }

        /// <summary>Gets or sets the unmanaged dispose call count.</summary>
        public int UnmanagedDisposeCallCount { get; private set; }

        /// <summary>Gets the disposed value for test.</summary>
        public bool DisposedValueForTest => DisposedValue;

        /// <summary>Performs ensure not disposed.</summary>
        public void EnsureNotDisposed() => CheckDisposed();

        /// <summary>Performs invoke dispose core.</summary>
        /// <param name="disposing">The disposing.</param>
        public void InvokeDisposeCore(bool disposing) => Dispose(disposing);

        /// <summary>Disposes managed.</summary>
        protected override void DisposeManaged()
        {
            ManagedDisposeCallCount++;
            if (throwOnManagedDispose)
            {
                throw new InvalidOperationException("managed failure");
            }
        }

        /// <summary>Disposes unmanaged.</summary>
        protected override void DisposeUnmanaged() => UnmanagedDisposeCallCount++;
    }

    /// <summary>Provides test support for default async disposable.</summary>
    private sealed class DefaultAsyncDisposable() : AsyncDisposable
    {
        /// <summary>Gets a value indicating whether disposed for test.</summary>
        public bool IsDisposedForTest => IsDisposed;

        /// <summary>Performs invoke dispose core async.</summary>
        /// <param name="disposing">The disposing.</param>
        /// <param name="cancellationToken">The cancellation token to observe.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public ValueTask InvokeDisposeCoreAsync(bool disposing, CancellationToken cancellationToken = default) => DisposeAsync(disposing, cancellationToken);
    }

    /// <summary>Provides test support for default disposable.</summary>
    private sealed class DefaultDisposable() : Disposable
    {
        /// <summary>Gets the disposed value for test.</summary>
        public bool DisposedValueForTest => DisposedValue;

        /// <summary>Performs invoke dispose core.</summary>
        /// <param name="disposing">The disposing.</param>
        public void InvokeDisposeCore(bool disposing) => Dispose(disposing);
    }

    /// <summary>Provides test support for i test contract.</summary>
    private interface ITestContract;

    /// <summary>Provides test support for test contract implementation.</summary>
    private sealed class TestContractImplementation : ITestContract;

    /// <summary>Provides test support for one arg model.</summary>
    private sealed class OneArgModel(string name)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;
    }

    /// <summary>Provides test support for two arg model.</summary>
    private sealed class TwoArgModel(string name, int age)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;
    }

    /// <summary>Provides test support for three arg model.</summary>
    private sealed class ThreeArgModel(string name, int age, bool enabled)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;

        /// <summary>Gets the enabled.</summary>
        public bool Enabled { get; } = enabled;
    }

    /// <summary>Provides test support for four arg model.</summary>
    private sealed class FourArgModel(string name, int age, bool enabled, double score)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;

        /// <summary>Gets the enabled.</summary>
        public bool Enabled { get; } = enabled;

        /// <summary>Gets the score.</summary>
        public double Score { get; } = score;
    }

    /// <summary>Provides test support for five arg model.</summary>
    private sealed class FiveArgModel(string name, int age, bool enabled, double score, long count)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;

        /// <summary>Gets the enabled.</summary>
        public bool Enabled { get; } = enabled;

        /// <summary>Gets the score.</summary>
        public double Score { get; } = score;

        /// <summary>Gets the count.</summary>
        public long Count { get; } = count;
    }

    /// <summary>Provides test support for missing one arg model.</summary>
    private sealed class MissingOneArgModel;

    /// <summary>Provides test support for missing two arg model.</summary>
    private sealed class MissingTwoArgModel(string name)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;
    }

    /// <summary>Provides test support for missing three arg model.</summary>
    private sealed class MissingThreeArgModel(string name, int age)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;
    }

    /// <summary>Provides test support for missing four arg model.</summary>
    private sealed class MissingFourArgModel(string name, int age, bool enabled)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;

        /// <summary>Gets the enabled.</summary>
        public bool Enabled { get; } = enabled;
    }

    /// <summary>Provides test support for missing five arg model.</summary>
    private sealed class MissingFiveArgModel(string name, int age, bool enabled, double score)
    {
        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the age.</summary>
        public int Age { get; } = age;

        /// <summary>Gets the enabled.</summary>
        public bool Enabled { get; } = enabled;

        /// <summary>Gets the score.</summary>
        public double Score { get; } = score;
    }
}
