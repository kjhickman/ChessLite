# ChessLite.Uci

[![NuGet](https://img.shields.io/nuget/vpre/ChessLite.Uci)](https://www.nuget.org/packages/ChessLite.Uci)

Reads and writes the lines of the Universal Chess Interface (UCI), for chess engines and for the programs that run them. It builds on [ChessLite](https://www.nuget.org/packages/ChessLite) for positions, moves and games.

`UciCommand` is what a GUI sends to an engine. `UciMessage` is what an engine sends to a GUI. Each record is one kind of line. `TryParse` reads a line without throwing, and `ToString()` writes it, always as one line.

The package reads and writes text only. Starting an engine process, timeouts and the search itself stay in your program.

## Requirements

- .NET 10.0 or later

## Installation

```sh
dotnet add package ChessLite.Uci --prerelease
```

## Run an engine from a GUI

```csharp
using System.Diagnostics;
using ChessLite;
using ChessLite.Uci;

var process = Process.Start(new ProcessStartInfo("/path/to/engine")
{
    RedirectStandardInput = true,
    RedirectStandardOutput = true,
})!;

var game = new Game();
var start = game.Position.Clone();
game.MakeUciMove("e2e4");

process.StandardInput.WriteLine(new UciCommand.Uci());
while (process.StandardOutput.ReadLine() is { } line)
{
    if (!UciMessage.TryParse(line, out var message))
    {
        continue;
    }

    switch (message)
    {
        case UciOption option:
            Console.WriteLine($"{option.Name} starts as {option.DefaultText}");
            break;
        case UciMessage.UciOk:
            process.StandardInput.WriteLine(new UciCommand.SetOption("Hash", "64"));
            process.StandardInput.WriteLine(new UciCommand.IsReady());
            break;
        case UciMessage.ReadyOk:
            // The start and the moves played from it. The standard start is written as startpos, any other as its FEN
            process.StandardInput.WriteLine(new UciCommand.Position(start, [.. game.GetMoveHistory()], chess960: false));
            process.StandardInput.WriteLine(new UciCommand.Go { MoveTimeMilliseconds = 1000 });
            break;
        case UciMessage.Info { Score: { } score } info:
            // Engines score from the side to move. ForWhite turns that into White's point of view
            Console.WriteLine($"{info.Depth}: {score.ForWhite(game.Position.SideToMove).Value} {string.Join(' ', info.Pv)}");
            break;
        case UciMessage.BestMove best when game.Position.TryParseUciMove(best.Move, out var move):
            game.MakeMove(move);
            process.StandardInput.WriteLine(new UciCommand.Quit());
            break;
    }
}
```

## Answer a GUI from an engine

```csharp
using ChessLite;
using ChessLite.Uci;

var game = new Game();
var hash = new UciOption.Spin("Hash", Default: 16, Min: 1, Max: 1024);

while (Console.ReadLine() is { } line)
{
    if (!UciCommand.TryParse(line, out var command))
    {
        continue;
    }

    switch (command)
    {
        case UciCommand.Uci:
            Console.WriteLine(new UciMessage.IdName("My engine"));
            Console.WriteLine(hash);
            Console.WriteLine(new UciMessage.UciOk());
            break;
        case UciCommand.IsReady:
            Console.WriteLine(new UciMessage.ReadyOk());
            break;
        case UciCommand.SetOption { Value: { } text } set when hash.Matches(set.Name) && hash.TryAccept(text, out var value):
            Console.WriteLine(new UciMessage.Info { Text = $"Hash is {value}" });
            break;
        case UciCommand.Position position:
            // A bad FEN leaves the game unchanged. An illegal move keeps the moves before it
            if (!position.TrySetUp(game, chess960: false, out var problem))
            {
                Console.WriteLine(new UciMessage.Info { Text = problem });
            }

            break;
        case UciCommand.Go go:
            var move = game.Position.GetLegalMoves().FirstOrDefault();
            Console.WriteLine(new UciMessage.Info { Depth = go.Depth ?? 1, Score = UciScore.Centipawns(0), Pv = [move.ToString()] });
            Console.WriteLine(new UciMessage.BestMove(move.ToString()));
            break;
        case UciCommand.Quit:
            return;
    }
}
```

## Reading rules

- In `go` and `info`, a number that does not fit its property is skipped, the same as text that is not a number. The property keeps an earlier value or stays `null`, and the rest of the line is read.
- An `info` line whose `multipv` cannot be read holds no message, because the rank of its variation is unknown.
- Moves in messages are text, as the engine wrote them. `Position.TryParseUciMove` turns one into a legal move.
- `go perft` is read and written too. UCI does not define it, but several engines share it.
