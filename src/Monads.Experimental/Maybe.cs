using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Monads.Experimental;

/// <summary>
///     An empty <see cref="Maybe{T}"/>.
/// </summary>
public readonly record struct Nothing
{
    /// <summary>
    ///     A boxed instance of <see cref="Nothing"/>.
    /// </summary>
    public static readonly object Boxed = new Nothing();
}

/// <summary>
///     A <see cref="Maybe{T}"/> that contains a value.
/// </summary>
public record struct Just<T>(T Value);

/// <summary>
///     An optional value.
/// </summary>
/// <typeparam name="T">The type of the contained value.</typeparam>
public readonly partial record struct Maybe<T>
{
    private readonly Just<T>? _just;

    /// <summary>
    ///     Constructs a <see cref="Maybe{T}"/> that contains nothing.
    /// </summary>
    public Maybe() =>
        _just = null;

    /// <summary>
    ///     Constructs a <see cref="Maybe{T}"/> that contains nothing.
    /// </summary>
    public Maybe(Nothing _) =>
        _just = null;

    /// <summary>
    ///     Constructs a <see cref="Maybe{T}"/> that contains a value.
    /// </summary>
    /// <param name="value">The contained value.</param>
    public Maybe(T value) =>
        _just = new(value);

    /// <summary>
    ///     Constructs a <see cref="Maybe{T}"/> that contains a value.
    /// </summary>
    /// <param name="just">The contained value wrapped in <see cref="Just{T}"/>.</param>
    public Maybe(Just<T> just) =>
        _just = just;

    /// <inheritdoc/>
    public override string ToString() =>
        _just is not null ? "Just " + _just.Value.Value : "Nothing";
}

// Pretending that C# supports type class instances. T_T
public readonly partial record struct Maybe<T> : IMonad<T>
{
    /// <inheritdoc cref="IMonad{T}.Docs.Bind"/>
    public Maybe<U> Bind<U>(Func<T, Maybe<U>> map) =>
        _just is not null
            ? map(_just.Value.Value)
            : default;

    /// <inheritdoc cref="IMonad{T}.Docs.Return"/>
    public static Maybe<T> Return(T value) =>
        value;
}

// The new `union` implementation.
[Union]
public readonly partial record struct Maybe<T> : IUnion
{
    /// <summary>
    ///     Returns the union value (i.e., either <see cref="Just{T}"/>
    ///     or <see cref="Nothing"/>).
    /// </summary>
    /// <remarks>
    ///     Cannot be an explicit interface implementation.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public object Value =>
        _just ?? Nothing.Boxed;

    /// <summary>
    ///     Whether the union contains a non-null value.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool HasValue =>
        true;

    /// <summary>
    ///     A non-boxing accessor for the <see cref="Nothing"/> union value.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool TryGetValue(out Nothing value)
    {
        value = default;
        return _just is null;
    }

    /// <summary>
    ///     A non-boxing accessor for the <see cref="Just{T}"/> union value.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool TryGetValue(out Just<T> value)
    {
        if (_just is not null)
        {
            value = _just.Value;
            return true;
        }
        else
        {
            value = default;
            return false;
        }
    }
}

/// <summary>
///     A static facade for creating <see cref="Maybe{T}"/> instances.
/// </summary>
public static class Maybe
{
    /// <inheritdoc cref="Just{T}"/>
    public static Just<T> Just<T>(T value) =>
        new(value);

    /// <inheritdoc cref="Nothing"/>
    public static Nothing Nothing =>
        new();
}
