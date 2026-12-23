using System.Collections;

namespace Monads;

/// <summary>
///     A finite probability distribution over values of type <typeparamref name="T"/>.
/// </summary>
/// <remarks>
///     Each outcome carries a probability (expected to sum to 1 over all
///     outcomes; use <see cref="Normalize()"/> to rescale weights that do not).
///     Duplicate values are kept as separate outcomes, exactly like
///     <see cref="List{T}"/> keeps duplicate elements; use
///     <see cref="ProbabilityOf(T)"/> to aggregate the probability of a value.
/// </remarks>
/// <param name="outcomes">The weighted outcomes.</param>
/// <typeparam name="T">The type of the outcome values.</typeparam>
public partial class Prob<T>(IEnumerable<(T Value, double Probability)> outcomes)
    : IEnumerable<(T Value, double Probability)>
{
    private readonly (T Value, double Probability)[] _outcomes =
        Validate(outcomes);

    /// <summary>
    ///     The weighted outcomes, in the order they were provided.
    /// </summary>
    public IReadOnlyList<(T Value, double Probability)> Outcomes =>
        _outcomes;

    /// <summary>
    ///     The sum of the probabilities of all outcomes.
    /// </summary>
    public double TotalProbability =>
        _outcomes.Sum(outcome => outcome.Probability);

    /// <inheritdoc/>
    public IEnumerator<(T Value, double Probability)> GetEnumerator() =>
        ((IEnumerable<(T Value, double Probability)>)_outcomes).GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() =>
        GetEnumerator();

    /// <summary>
    ///     Returns the total probability of the given value, summed over
    ///     all outcomes equal to it.
    /// </summary>
    /// <param name="value">The value to look up.</param>
    /// <returns>The summed probability, or 0 if the value never occurs.</returns>
    public double ProbabilityOf(T value) =>
        _outcomes
            .Where(outcome => EqualityComparer<T>.Default.Equals(outcome.Value, value))
            .Sum(outcome => outcome.Probability);

    /// <summary>
    ///     Rescales the outcome probabilities so that they sum to 1.
    /// </summary>
    /// <returns>The normalized distribution, or this instance if there is nothing to rescale.</returns>
    public Prob<T> Normalize()
    {
        var total = TotalProbability;

        return total > 0
            ? new Prob<T>(_outcomes.Select(outcome =>
                (outcome.Value, outcome.Probability / total)))
            : this;
    }

    /// <inheritdoc/>
    public override string ToString() =>
        "Prob [" +
        string.Join(", ", _outcomes.Select(outcome => $"({outcome.Value}, {outcome.Probability})")) +
        "]";

    private static (T Value, double Probability)[] Validate(
        IEnumerable<(T Value, double Probability)> outcomes)
    {
        var materialized = outcomes.ToArray();

        foreach (var (value, probability) in materialized)
        {
            if (!double.IsFinite(probability) || probability < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(outcomes),
                    probability,
                    $"Probability of '{value}' must be finite and non-negative.");
            }
        }

        return materialized;
    }
}

// Pretending that C# supports type class instances. T_T
public partial class Prob<T> : IMonad<T>
{
    /// <inheritdoc cref="IMonad{T}.Docs.Bind"/>
    public Prob<U> Bind<U>(Func<T, Prob<U>> map) =>
        new(_outcomes.SelectMany(outcome =>
            map(outcome.Value).Outcomes.Select(next =>
                (next.Value, outcome.Probability * next.Probability))));

    /// <inheritdoc cref="IMonad{T}.Docs.Return"/>
    public static Prob<T> Return(T value) =>
        new([(value, 1.0)]);
}

/// <summary>
///     A static facade for creating <see cref="Prob{T}"/> instances.
/// </summary>
public static class Prob
{
    /// <summary>
    ///     Returns a distribution that is certain to produce the specified value.
    /// </summary>
    /// <param name="value">The certain value.</param>
    /// <typeparam name="T"><inheritdoc cref="Prob{T}"/></typeparam>
    /// <returns>The constructed <see cref="Prob{T}"/>.</returns>
    public static Prob<T> Certain<T>(T value) =>
        Prob<T>.Return(value);

    /// <summary>
    ///     Returns an empty distribution (no outcomes).
    /// </summary>
    /// <typeparam name="T"><inheritdoc cref="Prob{T}"/></typeparam>
    /// <returns>The constructed <see cref="Prob{T}"/>.</returns>
    public static Prob<T> Empty<T>() =>
        new([]);

    /// <inheritdoc cref="From{T}(IEnumerable{(T, double)})"/>
    /// <typeparam name="T"><inheritdoc cref="Prob{T}"/></typeparam>
    /// <returns>The constructed <see cref="Prob{T}"/>.</returns>
    public static Prob<T> From<T>(IEnumerable<(T Value, double Probability)> outcomes) =>
        new(outcomes);

    /// <summary>
    ///     Returns a uniform distribution over the specified values:
    ///     each value is equally likely.
    /// </summary>
    /// <param name="values">The equally likely values.</param>
    /// <typeparam name="T"><inheritdoc cref="Prob{T}"/></typeparam>
    /// <returns>The constructed <see cref="Prob{T}"/>.</returns>
    public static Prob<T> Uniform<T>(params T[] values) =>
        values.Length is 0
            ? Empty<T>()
            : new(values.Select(value => (value, 1.0 / values.Length)));
}
