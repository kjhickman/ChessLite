#!/usr/bin/env python3
"""Usage: python3 scripts/chess960_perft_reference.py > src/ChessLite.Tests/chess960.perft"""

import argparse
import random
import re
import subprocess
import sys

DIVIDE_LINE = re.compile(r"^([a-h][1-8][a-h][1-8][nbrq]?): \d+$")
KNIGHT_PAIRS = [(0, 1), (0, 2), (0, 3), (0, 4), (1, 2), (1, 3), (1, 4), (2, 3), (2, 4), (3, 4)]


def back_rank(sp):
    rank = [None] * 8
    sp, light = divmod(sp, 4)
    rank[2 * light + 1] = "B"
    sp, dark = divmod(sp, 4)
    rank[2 * dark] = "B"
    sp, queen = divmod(sp, 6)
    empty = [f for f in range(8) if rank[f] is None]
    rank[empty[queen]] = "Q"
    empty = [f for f in range(8) if rank[f] is None]
    for index in KNIGHT_PAIRS[sp]:
        rank[empty[index]] = "N"
    for f, piece in zip([f for f in range(8) if rank[f] is None], "RKR"):
        rank[f] = piece
    return "".join(rank)


def shredder_rights(rank, lower):
    king = rank.index("K")
    rooks = [f for f, piece in enumerate(rank) if piece == "R"]
    files = [max(rooks), min(rooks)]
    assert files[1] < king < files[0]
    letters = "".join("abcdefgh"[f] for f in files)
    return letters if lower else letters.upper()


def start_fen(white_sp, black_sp):
    white = back_rank(white_sp)
    black = back_rank(black_sp)
    rights = shredder_rights(white, lower=False) + shredder_rights(black, lower=True)
    return f"{black.lower()}/pppppppp/8/8/8/8/PPPPPPPP/{white} w {rights} - 0 1"


class Engine:
    def __init__(self, path):
        self.process = subprocess.Popen(
            [path], stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, bufsize=1)
        self.send("uci")
        self.read_until("uciok")
        self.send("setoption name UCI_Chess960 value true")
        self.send("isready")
        self.read_until("readyok")

    def send(self, line):
        self.process.stdin.write(line + "\n")
        self.process.stdin.flush()

    def read_until(self, prefix):
        lines = []
        while True:
            line = self.process.stdout.readline()
            if not line:
                raise RuntimeError("engine exited")
            line = line.strip()
            lines.append(line)
            if line.startswith(prefix):
                return lines

    def set_position(self, fen, moves=()):
        suffix = " moves " + " ".join(moves) if moves else ""
        self.send(f"position fen {fen}{suffix}")

    def perft(self, fen, depth):
        self.set_position(fen)
        self.send(f"go perft {depth}")
        lines = self.read_until("Nodes searched")
        divide = [match[1] for match in map(DIVIDE_LINE.match, lines) if match]
        return int(lines[-1].split(":")[1]), divide

    def fen(self, fen, moves):
        self.set_position(fen, moves)
        self.send("d")
        return next(line[5:] for line in self.read_until("Checkers") if line.startswith("Fen: "))

    def close(self):
        self.send("quit")
        self.process.wait()


EDGE_CASES = [
    ("king b1 castles long with the rook on a1", "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1", 5),
    ("rook g1 castles to f1", "r3k1r1/pppppppp/8/8/8/8/PPPPPPPP/R3K1R1 w GAga - 0 1", 5),
    ("king stays on g1", "1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1", 5),
    ("king stays on c1", "r1k4r/pppppppp/8/8/8/8/PPPPPPPP/R1K4R w HAha - 0 1", 5),
    ("rook stays on f1", "r3kr2/pppppppp/8/8/8/8/PPPPPPPP/R3KR2 w FAfa - 0 1", 5),
    ("rook stays on d1", "3rk2r/pppppppp/8/8/8/8/PPPPPPPP/3RK2R w HDhd - 0 1", 5),
    ("king and rook swap kingside", "r4kr1/pppppppp/8/8/8/8/PPPPPPPP/R4KR1 w GAga - 0 1", 5),
    ("king and rook swap queenside", "2rk3r/pppppppp/8/8/8/8/PPPPPPPP/2RK3R w HChc - 0 1", 5),
    ("enemy rook behind the queenside castling rook", "4k3/8/8/8/8/8/8/rR1K4 w B - 0 1", 5),
    ("enemy queen behind the queenside castling rook", "4k3/8/8/8/8/8/8/qR1K4 w B - 0 1", 5),
    ("enemy rook behind the kingside castling rook", "4k3/8/8/8/8/8/8/4K1Rr w G - 0 1", 5),
    ("black castling rook shields the king's destination", "Rr1k4/8/8/8/8/8/8/4K3 b b - 0 1", 5),
    ("inner castling rook with a second rook outside", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", 5),
    ("outer castling rook blocked by a second rook", "4k3/8/8/8/8/8/8/4K1RR w H - 0 1", 5),
    ("both rights with the king between its rooks on c1", "r1k1r2q/pppppppp/8/8/8/8/PPPPPPPP/R1K1R2Q w EAea - 0 1", 5),
    ("attacked transit squares on the back rank", "r3k2r/8/8/8/8/8/6b1/RK5R w HAha - 0 1", 5),
    ("castling rook pinned on the back rank", "4k3/8/8/8/8/8/8/rRK4R w HB - 0 1", 5),
    ("castling while the king is in check", "4k3/8/8/8/8/8/8/R2rK2R w HA - 0 1", 5),
    ("published FRC perft position", "bqnb1rkr/pp3ppp/3ppn2/2p5/5P2/P2P4/NPP1P1PP/BQ1BNRKR w HFhf - 2 9", 5),
]

FRC_STARTS = [0, 1, 95, 191, 287, 383, 479, 518, 575, 671, 767, 863, 959]
DFRC_STARTS = [(0, 959), (518, 0), (100, 700), (333, 444), (812, 37)]


def playout_positions(engine, rng, count, plies):
    positions = []
    while len(positions) < count:
        white_sp = rng.randrange(960)
        black_sp = white_sp if rng.random() < 0.5 else rng.randrange(960)
        start = start_fen(white_sp, black_sp)
        moves = []
        for _ in range(rng.randrange(*plies)):
            nodes, legal = engine.perft(engine.fen(start, moves), 1)
            assert nodes == len(legal), "every divide line parsed"
            if not legal:
                break
            moves.append(rng.choice(sorted(legal)))
        fen = engine.fen(start, moves)
        if fen.split()[2] != "-":
            positions.append((f"FRC {white_sp}/{black_sp} after {len(moves)} plies", fen, 4))
    return positions


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--engine", default="stockfish")
    parser.add_argument("--seed", type=int, default=960)
    parser.add_argument("--playouts", type=int, default=24)
    args = parser.parse_args()

    engine = Engine(args.engine)
    rng = random.Random(args.seed)
    cases = list(EDGE_CASES)
    cases += [(f"FRC start {sp}", start_fen(sp, sp), 5) for sp in FRC_STARTS]
    cases += [(f"DFRC start {w}/{b}", start_fen(w, b), 5) for w, b in DFRC_STARTS]
    cases += playout_positions(engine, rng, args.playouts, (8, 40))

    for label, fen, depth in cases:
        counts = [engine.perft(fen, d)[0] for d in range(1, depth + 1)]
        fields = " ".join(f";D{d} {n}" for d, n in enumerate(counts, start=1))
        print(f"{fen} {fields} ;c0 \"{label}\"")
        sys.stdout.flush()

    engine.close()


if __name__ == "__main__":
    main()
