# List all available commands
default:
    @just --list --unsorted

# Run benchmarks in release mode, passing any arguments to BenchmarkDotNet
[positional-arguments]
bench *args:
    dotnet run --project src/ChessLite.Benchmarks/ChessLite.Benchmarks.csproj --configuration Release -- "$@"

# Benchmark a release, commit the results to src/ChessLite.Benchmarks/Results and tag that commit
[positional-arguments]
release tag:
    #!/usr/bin/env bash
    set -euo pipefail
    tag="$1"
    project=src/ChessLite.Benchmarks/ChessLite.Benchmarks.csproj
    results=src/ChessLite.Benchmarks/Results

    [[ "$tag" == v* ]] || { echo "error: tag '$tag' must start with v" >&2; exit 1; }
    git check-ref-format "refs/tags/$tag" || { echo "error: '$tag' is not a valid tag name" >&2; exit 1; }
    if git rev-parse --quiet --verify "refs/tags/$tag" >/dev/null; then echo "error: tag $tag already exists" >&2; exit 1; fi
    [[ -z "$(git status --porcelain)" ]] || { echo "error: working tree is not clean" >&2; git status --short >&2; exit 1; }

    artifacts="$(mktemp -d)"
    echo "BenchmarkDotNet artifacts: $artifacts"

    dotnet run --project "$project" --configuration Release -- --filter '*' --stopOnFirstError --job dry --artifacts "$artifacts/dry"
    dotnet run --project "$project" --configuration Release -- --filter '*' --stopOnFirstError --iterationTime 250 --maxIterationCount 30 --exporters github --artifacts "$artifacts/full"

    shopt -s nullglob
    reports=("$artifacts"/full/results/ChessLite.Benchmarks.*-report-github.md)
    (( ${#reports[@]} > 0 )) || { echo "error: no reports in $artifacts/full/results" >&2; exit 1; }

    staged="$artifacts/Results"
    mkdir "$staged"
    for report in "${reports[@]}"; do
        class="${report##*/ChessLite.Benchmarks.}"
        cp "$report" "$staged/${class%-report-github.md}.md"
    done
    echo "$tag" > "$staged/VERSION"

    rm -rf "$results"
    cp -R "$staged" "$results"
    git add --all -- "$results"
    git commit --quiet --message "bench: record $tag results" -- "$results"
    git tag "$tag"
    rm -rf "$artifacts"
    git show --stat --oneline HEAD
    echo "Tagged $tag. Push with: git push origin HEAD $tag"

# Run dotnet-trace at its pinned version
[positional-arguments]
dotnet-trace *args:
    @dotnet dnx dotnet-trace@10.0.750501 -- "$@"

# Run pvanalyze at its pinned version
[positional-arguments]
pvanalyze *args:
    @dotnet dnx pvanalyze@0.0.1 -- "$@"
