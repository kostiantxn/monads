namespace Monads.Examples;

public static class Operators
{
    public static void Examples()
    {
        Console.WriteLine(
            Parse<int>("-12345")
            >> (x => -x)
            >> (x => x + 0.67)
            >> Divide(by: 10));

        Console.WriteLine(
            Parse<double>("-12345")
            >> Divide(by: 0)
            >> (x => $"number: {x}"));

        static Result<T> Parse<T>(string input) where T : IParsable<T> =>
            Result.Try(() => T.Parse(input, null));

        static Func<double, Result<double>> Divide(double by) =>
            value =>
                by != 0
                    ? Result.Ok(value / by) 
                    : Result.Error<double>(new DivideByZeroException());
    }
}