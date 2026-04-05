using System.Numerics;
using Monads.Experimental;
using static Examples;

Console.WriteLine(Parse<int>("5"));
Console.WriteLine(Parse<int>("x"));
Console.WriteLine();
Console.WriteLine(Divide<int>("x", "2"));
Console.WriteLine(Divide<int>("5", "y"));
Console.WriteLine(Divide<int>("5", "0"));
Console.WriteLine(Divide<int>("5", "2"));
Console.WriteLine();

var maybe = Divide<double>("-5", "2");
var value = maybe switch
{
    Nothing => "nothing",
    Just<double> { Value: var x } => $"just {x}"
};

Console.WriteLine(value);

internal static class Examples
{
    public static Maybe<T> Parse<T>(string value) where T : IParsable<T> =>
        T.TryParse(value, provider: null, out var parsed)
            ? parsed
            : Maybe.Nothing;

    public static Maybe<T> Divide<T>(T x, T y) where T : INumber<T> =>
        y != T.Zero
            ? x / y
            : Maybe.Nothing;

    public static async Maybe<T> Divide<T>(string a, string b) where T : INumber<T>, IParsable<T>
    {
        var x = await Parse<T>(a);
        var y = await Parse<T>(b);
        var z = await Divide(x, y);

        return z;
    }
}
