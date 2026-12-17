#!/usr/bin/env python3
# /// script
# requires-python = ">=3.12"
# dependencies = ["chess==2.0.0"]
# ///
"""Regenerate with uv run --script scripts/polyglot_reference.py --output src/ChessLite.Tests/TestData/Polyglot."""

import argparse
import json
from pathlib import Path
import struct

import chess
import chess.polyglot

ENTRY = struct.Struct('>QHHI')
PROMOTION_CODES = {None: 0, chess.KNIGHT: 1, chess.BISHOP: 2, chess.ROOK: 3, chess.QUEEN: 4}

BOOK: list[tuple[str, list[tuple[str, int, int]]]] = [
    ('', [('e2e4', 100, 0), ('d2d4', 80, 7), ('g1f3', 40, 0), ('c2c4', 20, 0), ('b1c3', 0, 0), ('e2e5', 50, 0)]),
    ('e2e4', [('c7c5', 60, 0), ('e7e5', 50, 0), ('e7e6', 10, 0x12345678)]),
    ('e2e4 e7e5', [('g1f3', 90, 0), ('f1c4', 15, 0)]),
    ('e2e4 e7e5 g1f3', [('b8c6', 70, 0), ('g8f6', 30, 0)]),
    ('e2e4 e7e5 g1f3 b8c6', [('f1b5', 55, 0), ('f1c4', 45, 0), ('d2d4', 20, 0)]),
    ('e2e4 e7e5 g1f3 b8c6 f1c4 g8f6 d2d3 f8c5', [('e1h1', 30, 0), ('c2c3', 25, 0), ('e1d2', 1, 0)]),
    ('e2e4 c7c5', [('g1f3', 75, 0), ('b1c3', 25, 0)]),
    ('d2d4', [('g8f6', 65, 0), ('d7d5', 55, 0), ('c7c5', 65535, 0xFFFFFFFF), ('d7d4', 65, 0)]),
    ('d2d4 d7d5 c2c4 e7e6 b1c3 g8f6 c1g5 f8e7 e2e3 b8d7 g1f3 e8h8', [('a1c1', 12, 0), ('f1d3', 8, 0)]),
    ('d2d4 d7d5 c2c4 c7c6 b1c3 g8f6 g1f3 d5c4 a2a4 c8f5 e2e3 e7e6 f1c4 f8b4 e1h1 b8d7 d1e2', [('e8h8', 40, 0), ('e8a8', 3, 0)]),
    ('e2e4 d7d5 e4e5 f7f5', [('e5f6', 5, 0), ('d2d4', 4, 0)]),
    ('4k3/P7/8/8/8/8/8/4K3 w - - 0 1', [('a7a8q', 9, 0), ('a7a8n', 2, 0), ('a7a8r', 1, 0), ('a7a8b', 1, 0)]),
    ('r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1', [('e8a8', 6, 0), ('e8h8', 6, 0), ('a8a1', 2, 0)]),
]

PROBES = [
    '',
    'e2e4',
    'e2e4 e7e5',
    'e2e4 e7e5 g1f3',
    'e2e4 e7e5 g1f3 b8c6',
    'e2e4 e7e5 g1f3 b8c6 f1c4 g8f6 d2d3 f8c5',
    'e2e4 c7c5',
    'd2d4',
    'd2d4 d7d5 c2c4 e7e6 b1c3 g8f6 c1g5 f8e7 e2e3 b8d7 g1f3 e8h8',
    'd2d4 d7d5 c2c4 c7c6 b1c3 g8f6 g1f3 d5c4 a2a4 c8f5 e2e3 e7e6 f1c4 f8b4 e1h1 b8d7 d1e2',
    'e2e4 d7d5 e4e5 f7f5',
    '4k3/P7/8/8/8/8/8/4K3 w - - 0 1',
    'r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1',
    'a2a3',
    'e2e4 e7e5 g1f3 b8c6 f1b5',
    '4k3/P7/8/8/8/8/8/4K3 b - - 0 1',
]


def board_at(start: str) -> chess.Board:
    if '/' in start:
        return chess.Board(start)

    board = chess.Board()
    for uci in start.split():
        board.push(board.parse_uci(uci))
    return board


def encode(uci: str) -> int:
    move = chess.Move.from_uci(uci)
    return PROMOTION_CODES[move.promotion] << 12 | move.from_square << 6 | move.to_square


def write_book(path: Path) -> None:
    entries = [
        (chess.polyglot.zobrist_hash(board_at(start)), encode(uci), weight, learn)
        for start, moves in BOOK
        for uci, weight, learn in moves
    ]
    entries.sort(key=lambda entry: entry[0])
    path.write_bytes(b''.join(ENTRY.pack(*entry) for entry in entries))


def write_expected(book: Path, path: Path) -> None:
    with chess.polyglot.open_reader(book) as reader, path.open('w', newline='\n') as output:
        for start in PROBES:
            board = board_at(start)
            entries = [
                {'move': board.uci(entry.move, chess960=True), 'weight': entry.weight, 'learn': entry.learn}
                for entry in reader.find_all(board, minimum_weight=0)
            ]
            output.write(json.dumps({'fen': board.fen(), 'entries': entries}) + '\n')


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    book = args.output / 'reference.bin'
    write_book(book)
    write_expected(book, args.output / 'reference.jsonl')


if __name__ == '__main__':
    main()
