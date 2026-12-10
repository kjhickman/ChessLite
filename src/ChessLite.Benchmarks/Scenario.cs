namespace ChessLite.Benchmarks;

public abstract record Scenario(string Label)
{
    public sealed override string ToString() => Label;
}

public sealed record FenScenario(string Label, string Fen) : Scenario(Label);
