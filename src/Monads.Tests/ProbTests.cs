namespace Monads.Tests;

public class ProbTests
{
    private const double Tolerance = 1e-9;

    private static Prob<int> Die() =>
        Prob.Uniform(1, 2, 3, 4, 5, 6);

    private static async Prob<int> SumOfTwoDice()
    {
        var a = await Die();
        var b = await Die();

        return a + b;
    }

    [Fact]
    public void Return_WrapsValueWithProbabilityOne()
    {
        var prob = Prob<int>.Return(42);

        Assert.Single(prob.Outcomes);
        Assert.Equal(42, prob.Outcomes[0].Value);
        Assert.Equal(1.0, prob.Outcomes[0].Probability);
    }

    [Fact]
    public void Certain_IsCertain()
    {
        var prob = Prob.Certain("heads");

        Assert.Equal(1.0, prob.ProbabilityOf("heads"));
        Assert.Equal(0.0, prob.ProbabilityOf("tails"));
    }

    [Fact]
    public void Empty_HasNoOutcomes()
    {
        var prob = Prob.Empty<int>();

        Assert.Empty(prob.Outcomes);
        Assert.Equal(0.0, prob.TotalProbability);
    }

    [Fact]
    public void Uniform_GivesEachValueEqualProbability()
    {
        var prob = Prob.Uniform("a", "b", "c");

        Assert.Equal(3, prob.Outcomes.Count);
        Assert.All(prob.Outcomes, outcome =>
            Assert.Equal(1.0 / 3.0, outcome.Probability, precision: 12));
        Assert.Equal(1.0, prob.TotalProbability, precision: 12);
    }

    [Fact]
    public void Uniform_WithNoValues_IsEmpty() =>
        Assert.Empty(Prob.Uniform<int>().Outcomes);

    [Fact]
    public void From_PreservesGivenOutcomesInOrder()
    {
        var prob = Prob.From(new[] { (1, 0.25), (2, 0.75) });

        Assert.Equal(prob.Outcomes, prob);
        Assert.Equal(1, prob.Outcomes[0].Value);
        Assert.Equal(2, prob.Outcomes[1].Value);
    }

    [Fact]
    public void Constructor_Throws_WhenProbabilityIsNegative() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Prob<int>([(1, -0.5)]));

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_Throws_WhenProbabilityIsNotFinite(double probability) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Prob<int>([(1, probability)]));

    [Fact]
    public void ProbabilityOf_SumsProbabilitiesOfDuplicateValues()
    {
        var prob = new Prob<int>([(1, 0.25), (2, 0.5), (1, 0.25)]);

        Assert.Equal(0.5, prob.ProbabilityOf(1));
        Assert.Equal(0.5, prob.ProbabilityOf(2));
    }

    [Fact]
    public void ProbabilityOf_UnknownValue_IsZero() =>
        Assert.Equal(0.0, Prob.Uniform(1, 2).ProbabilityOf(3));

    [Fact]
    public void TotalProbability_SumsAllOutcomes() =>
        Assert.Equal(0.8, new Prob<int>([(1, 0.3), (2, 0.5)]).TotalProbability, precision: 12);

    [Fact]
    public void Normalize_RescalesProbabilitiesToSumToOne()
    {
        var prob = new Prob<int>([(1, 2.0), (2, 6.0)]).Normalize();

        Assert.Equal(0.25, prob.ProbabilityOf(1));
        Assert.Equal(0.75, prob.ProbabilityOf(2));
        Assert.Equal(1.0, prob.TotalProbability, precision: 12);
    }

    [Fact]
    public void Normalize_WithZeroTotal_ReturnsSameInstance()
    {
        var prob = new Prob<int>([(1, 0.0)]);

        Assert.Same(prob, prob.Normalize());
    }

    [Fact]
    public void Bind_MultipliesProbabilities()
    {
        var coin = new Prob<string>([("H", 0.6), ("T", 0.4)]);

        var bound = coin.Bind(x =>
            new Prob<string>([(x + x, 0.25), (x, 0.75)]));

        Assert.Equal(4, bound.Outcomes.Count);
        Assert.Equal(0.6 * 0.25, bound.ProbabilityOf("HH"), precision: 12);
        Assert.Equal(0.4 * 0.75, bound.ProbabilityOf("T"), precision: 12);
    }

    [Fact]
    public void Bind_PreservesTotalProbability() =>
        Assert.Equal(1.0, Die().Bind(x => Die()).TotalProbability, precision: 12);

    [Fact]
    public void Bind_Empty_YieldsNoOutcomes_AndDoesNotInvokeMap()
    {
        var invoked = false;

        var bound = Prob.Empty<int>().Bind(x =>
        {
            invoked = true;
            return Prob<int>.Return(x);
        });

        Assert.Empty(bound.Outcomes);
        Assert.False(invoked);
    }

    [Fact]
    public void Return_Bind_AppliesFunctionToTheValue()
    {
        Func<int, Prob<int>> f = x => Prob.Uniform(x, x + 1);

        AssertDistributionEqual(f(3), Prob<int>.Return(3).Bind(f));
    }

    [Fact]
    public void Bind_Return_RestoresTheOriginalDistribution() =>
        AssertDistributionEqual(Die(), Die().Bind(Prob<int>.Return));

    [Fact]
    public void Bind_IsAssociative()
    {
        Func<int, Prob<int>> f = x => Prob.Uniform(x, x + 1);
        Func<int, Prob<int>> g = x => Prob.Uniform(x * 10);

        AssertDistributionEqual(
            Die().Bind(x => f(x).Bind(g)),
            Die().Bind(f).Bind(g));
    }

    [Fact]
    public void Async_TwoDice_HasExpectedDistribution()
    {
        var twoDice = SumOfTwoDice();

        Assert.Equal(36, twoDice.Outcomes.Count);
        Assert.Equal(1.0, twoDice.TotalProbability, precision: 12);
        Assert.Equal(6.0 / 36.0, twoDice.ProbabilityOf(7), precision: 12);
        Assert.Equal(1.0 / 36.0, twoDice.ProbabilityOf(2), precision: 12);
        Assert.Equal(1.0 / 36.0, twoDice.ProbabilityOf(12), precision: 12);
    }

    [Fact]
    public void Async_AwaitingEmpty_ShortCircuitsRemainingComputation()
    {
        var reached = false;

        async Prob<int> FromEmpty()
        {
            var x = await Prob.Empty<int>();
            reached = true;

            return x + 1;
        }

        Assert.Empty(FromEmpty().Outcomes);
        Assert.False(reached);
    }

    [Fact]
    public void Operators_Map_TransformsValuesKeepingProbabilities()
    {
        var tens = Die() >> (x => x * 10);

        Assert.Equal(6, tens.Outcomes.Count);
        Assert.Equal(1.0 / 6.0, tens.ProbabilityOf(60), precision: 12);
    }

    [Fact]
    public void Operators_Chain_ReplacesValuesKeepingProbabilities()
    {
        var zeros = Die() >> Prob.Certain(0);

        Assert.Equal(6, zeros.Outcomes.Count);
        Assert.Equal(1.0, zeros.ProbabilityOf(0), precision: 12);
    }

    private static void AssertDistributionEqual<T>(Prob<T> expected, Prob<T> actual)
    {
        Assert.Equal(expected.Outcomes.Count, actual.Outcomes.Count);

        foreach (var (expectedOutcome, actualOutcome) in
            expected.Outcomes.Zip(actual.Outcomes))
        {
            Assert.Equal(expectedOutcome.Value, actualOutcome.Value);
            Assert.True(
                Math.Abs(expectedOutcome.Probability - actualOutcome.Probability) <= Tolerance,
                $"Expected probability {expectedOutcome.Probability}, got {actualOutcome.Probability}.");
        }
    }
}
