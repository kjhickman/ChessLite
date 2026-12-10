# List all available commands
default:
    @just --list --unsorted

# Run benchmarks in release mode, passing any arguments to BenchmarkDotNet
[positional-arguments]
bench *args:
    dotnet run --project src/ChessLite.Benchmarks/ChessLite.Benchmarks.csproj --configuration Release -- "$@"

# Run dotnet-trace at its pinned version
[positional-arguments]
dotnet-trace *args:
    @dotnet dnx dotnet-trace@10.0.750501 -- "$@"

# Run pvanalyze at its pinned version
[positional-arguments]
pvanalyze *args:
    @dotnet dnx pvanalyze@0.0.1 -- "$@"
