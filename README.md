# ChessLite

[![NuGet](https://img.shields.io/nuget/vpre/ChessLite)](https://www.nuget.org/packages/ChessLite)
[![Build and Test](https://github.com/kjhickman/ChessLite/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/kjhickman/ChessLite/actions/workflows/ci.yml)

A lightweight, high-performance chess library for .NET. ChessLite provides fast move generation, legal move validation, and game state management using modern chess engine data structures and methods.

This library just provides some core chess logic that may be suitable for writing a high-performance chess engine, creating a chess GUI, or even a chess game.

## Requirements

- .NET 10.0 or later

## Installation

```sh
dotnet add package ChessLite --prerelease
```

## Example Usage

```csharp
using ChessLite;
using ChessLite.Parsing;

// Create a new game
var game = new Game();

// Or start from a specific position
var position = Fen.Parse("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
var gameFromFen = new Game(position);

// Parse an immutable PGN record, then create a mutable game when needed
var pgnRecord = Pgn.Parse("1. e4 e5 2. Nf3 Nc6 3. Bb5 a6 1-0");
var pgnGame = pgnRecord.CreateGame();
var pgnFinalPosition = pgnRecord.FinalPosition;

// Game holds the move history, and game.Position answers questions about the current board
// Get all legal moves as an array
foreach (var move in game.Position.GetLegalMoves())
{
    Console.WriteLine(move);
}

// Or with zero allocations (moves written to buffer)
Span<Move> movesBuffer = stackalloc Move[Move.MaxLegalMoves];
var moveCount = game.Position.WriteLegalMoves(movesBuffer);

// Ask the position itself: whose turn it is, whether that side is in check, and which of its pieces are pinned
PlayerColor sideToMove = game.Position.SideToMove;
bool inCheck = game.Position.IsInCheck();
Bitboard pinned = game.Position.GetPinnedPieces();

// Resolve a UCI move to a legal move without playing it
if (game.Position.TryParseUciMove("e2e4", out var parsedMove))
{
    Console.WriteLine(game.Position.GivesCheck(parsedMove));
}

// Make a move using UCI notation
game.MakeUciMove("e2e4");

// Or with short algebraic notation (SAN)
game.MakeSanMove("Nf6");

// Read the piece changes of the last move, for example to update an evaluation incrementally
MoveDelta lastMoveDelta = MoveDelta.From(game.LastMove);

// Undo the last move
game.UndoMove();

// Format the current position as FEN or snapshot the current game as PGN
string fen = Fen.Format(game);
string pgn = Pgn.Format(Pgn.FromGame(game));

// Chess960: parse Shredder-FEN or X-FEN, and castle in UCI_Chess960 notation by moving the king onto its rook
var chess960Game = new Game(Fen.Parse("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1"));
chess960Game.MakeUciMove("b1a1", chess960: true);

// Write moves in UCI_Chess960 notation, where Black's short castle is b8h8
foreach (var move in chess960Game.Position.GetLegalMoves())
{
    Console.WriteLine(Uci.Format(move, chess960: true));
}

// Start from a Chess960 position by Scharnagl number, where 518 is the standard position,
// or give each side its own number for Double Chess960
var numbered960Game = new Game(Chess960.CreatePosition(Random.Shared.Next(Chess960.PositionCount)));
var double960Position = Chess960.CreatePosition(white: 0, black: 959);

// Whether a castling right still held needs Chess960 notation, for example to set UCI_Chess960
bool needsChess960Notation = numbered960Game.Position.HasChess960CastlingRights;
```

## Syzygy Tablebases

`ChessLite.Syzygy` probes Syzygy endgame tablebases (`.rtbw` and `.rtbz` files). It is a C# port of [Fathom](https://github.com/jdart1/Fathom), whose MIT notice is in [THIRD-PARTY-NOTICES.md](https://github.com/kjhickman/ChessLite/blob/main/THIRD-PARTY-NOTICES.md).

```csharp
using ChessLite;
using ChessLite.Parsing;
using ChessLite.Syzygy;

// Separate several directories with Path.PathSeparator
using var tables = SyzygyTablebases.Load("/path/to/syzygy");
var endgame = Fen.Parse("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1");

// Win, draw, or loss for the side to move, and plies to the next capture or pawn move
if (tables.TryProbeWdl(endgame, out var wdl) && tables.TryProbeDtz(endgame, out var dtz))
{
    Console.WriteLine($"{wdl} {dtz}");
}

// Rank every legal move; the highest rank keeps the best result, and all wins within the fifty-move rule share it.
// TryProbeRoot takes a Game because the game's history counts a repeating move as a draw.
var game = new Game(endgame);
Span<SyzygyRootMove> rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];
if (tables.TryProbeRoot(game, useRule50: true, rootMoves, out var rootMoveCount, out _))
{
    var best = rootMoves[..rootMoveCount].ToArray().MaxBy(rootMove => rootMove.Rank);
}
```

## Polyglot Opening Books

`PolyglotBook` reads the moves a Polyglot opening book (`.bin`) stores for a position. `PolyglotBook.Open` memory-maps the file and keeps it mapped until `Dispose`. `PolyglotBook.Load` reads a whole book from a stream, rejects one that is not sorted by key, and holds no file, so the file can be replaced while the book is in use and the book needs no disposal.

```csharp
using ChessLite;
using ChessLite.Parsing;

using var book = PolyglotBook.Open("/path/to/book.bin");

// Every legal book move for the position, in file order, with its weight; choosing among them is up to you
Span<PolyglotEntry> entries = stackalloc PolyglotEntry[Move.MaxLegalMoves];
var entryCount = book.WriteEntries(new Game().Position, entries);
foreach (var entry in entries[..entryCount])
{
    Console.WriteLine($"{entry.Move} {entry.Weight}");
}

// Or read the whole book into memory
PolyglotBook loaded;
using (var stream = File.OpenRead("/path/to/book.bin"))
{
    loaded = PolyglotBook.Load(stream);
}
```

`PolyglotBookBuilder` writes a book. You choose which moves go in and how much each weighs. The builder computes keys and move codes, merges transpositions, fits weights into 16 bits, and writes entries in key order.

```csharp
using ChessLite;
using ChessLite.Parsing;

var builder = new PolyglotBookBuilder();
using var games = File.OpenText("/path/to/games.pgn");
foreach (var entry in Pgn.ReadGames(games))
{
    if (!entry.TryParse(out var record))
    {
        continue;
    }

    // Each of the first 20 moves of each game adds 1 to that move's weight in its position
    var game = new Game(record.InitialPosition);
    foreach (var move in record.Mainline.Take(20))
    {
        builder.Add(game.Position, move);
        game.MakeMove(move);
    }
}

using var file = File.Create("/path/to/book.bin");
builder.WriteTo(file);
```

## UCI Engines and GUIs

The [ChessLite.Uci](https://www.nuget.org/packages/ChessLite.Uci) package reads and writes UCI commands and messages, such as `position`, `go`, `info` and `bestmove`. Its [README](https://github.com/kjhickman/ChessLite/blob/main/src/ChessLite.Uci/README.md) shows a GUI and an engine.

```sh
dotnet add package ChessLite.Uci --prerelease
```

## Acknowledgments

- For the inspiration to start this project, [this video](https://youtu.be/w4FFX_otR-4?si=gOWyYTxIoEBOXrBn) by [Bartek Spitza](https://github.com/bartekspitza)
- The chess programming community at the [Chess Programming Wiki](https://www.chessprogramming.org)
