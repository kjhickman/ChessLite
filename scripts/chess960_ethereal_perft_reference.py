#!/usr/bin/env python3
"""Usage: python3 scripts/chess960_ethereal_perft_reference.py > src/ChessLite.Tests/chess960-ethereal.perft"""

import urllib.request
from pathlib import Path

SOURCE = "https://raw.githubusercontent.com/AndyGrant/Ethereal/504be27c7e8595c687110e7cdbd33ad17b49016c/src/perft/fischer.epd"
MAX_DEPTH = 4
COVERED = Path(__file__).resolve().parent.parent / "src" / "ChessLite.Tests" / "chess960.perft"


def main():
    covered = {line.split(" ;")[0] for line in COVERED.read_text().splitlines()}
    with urllib.request.urlopen(SOURCE) as response:
        lines = response.read().decode().splitlines()

    for number, line in enumerate(lines, start=1):
        fen, *counts = line.split(" ;")
        if fen in covered:
            continue
        kept = [count for count in counts if int(count.split(" ")[0][1:]) <= MAX_DEPTH]
        print(f"{fen} ;{' ;'.join(kept)} ;c0 \"Ethereal FRC #{number}\"")


if __name__ == "__main__":
    main()
