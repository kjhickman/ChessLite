#!/usr/bin/env python3
# /// script
# requires-python = ">=3.12"
# dependencies = ["chess==2.0.0"]
# ///
"""Regenerate with uv run --script scripts/notation_reference.py --output src/ChessLite.Tests/notation-reference.jsonl."""

import argparse
from collections import Counter
from dataclasses import dataclass
import io
import json
from pathlib import Path
import random
import re
import subprocess
import sys
import tempfile
from typing import TypedDict

import chess
import chess.pgn

KOKOPU = 'kokopu@4.13.4'
DISAMBIGUATION = re.compile(r'[KQRBN]([a-h][1-8]|[a-h]|[1-8])x?[a-h][1-8][+#]?$')
ADJACENT_COMMENTS = re.compile(r'(?:\{[^}]+\}\s*){2,}')
FIXTURE_PLY_FIELDS = ('san', 'uci', 'uci960', 'castle', 'afterFen', 'comment')


class Ply(TypedDict):
    san: str
    uci: str
    uci960: str
    castle: bool
    afterFen: str
    comment: str | None
    enPassant: bool
    legalEnPassant: bool
    nags: list[int]
    variations: int


class Observation(TypedDict):
    initialFen: str
    headers: dict[str, str]
    plies: list[Ply]


@dataclass(frozen=True)
class Draft:
    id: str
    pgn: str
    ply_count: int


def curated_drafts() -> list[Draft]:
    chess960_start = 'nrbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/NRBQKBNR w HBhb - 0 1'
    promotion = '4k3/1P4P1/8/8/8/8/8/4K3 w - - 0 1'
    ambiguity = '8/7k/8/8/Q7/8/8/Q2QK3 w - - 0 1'
    ambiguous_moves = '1. Qa1d4 Kh6 2. Qd4a1 Kh7 3. Q4d4 Kh6 4. Q4a4 Kh7 5. Qdd4'
    return [
        render_draft('orthodox-castles', '1. e4 {book} e5 2. Nf3 Nc6 3. Bb5 a6 4. Ba4 Nf6 5. O-O Be7 6. Re1 b5 7. Bb3 O-O', 14, '1-0'),
        render_draft('orthodox-queenside', '1. O-O-O $1 {note one} {note two} (1. O-O) O-O-O', 2, '1/2-1/2',
                     'r3k2r/pppppppp/8/8/8/8/PPPPPPPP/R3K2R w KQkq - 0 1'),
        render_draft('en-passant', '1. e4 a6 2. e5 d5 $1 {capture is available} 3. exd6', 5, annotator='Café'),
        render_draft('promotion', '1. g8=R+ {underpromotion} Ke7 2. b8=Q', 3, '1/2-1/2', promotion),
        render_draft('fools-mate', '1. f3 e5 2. g4 Qh4# {mate}', 4, '0-1'),
        render_draft('san-disambiguation', ambiguous_moves, 9, fen=ambiguity),
        render_draft('960-stationary-king', '1. O-O {note one} {note two} (1. O-O-O {skip me}) O-O {other}', 2,
                     '1/2-1/2', '1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1', chess960=True),
        render_draft('960-swap', '1. O-O O-O', 2, fen='r4kr1/pppppppp/8/8/8/8/PPPPPPPP/R4KR1 w GAga - 0 1', chess960=True),
        render_draft('960-inner-rook', '1. O-O', 1, fen='4k3/8/8/8/8/8/8/4K1RR w G - 0 1', chess960=True),
        render_draft('960-long-king-travel', '1. O-O-O {long castle} O-O', 2,
                     fen='r3k2r/pppppppp/8/8/8/8/PPPPPPPP/R4K1R w HAha - 0 1', chess960=True),
        render_draft('960-queenside', '1. O-O-O $1 (1. O-O) O-O-O', 2, '1-0',
                     'r1k4r/pppppppp/8/8/8/8/PPPPPPPP/R1K4R w HAha - 0 1', chess960=True),
        render_draft('960-en-passant', '1. e4 a6 2. e5 d5 $1 {capture is available} 3. exd6', 5,
                     fen=chess960_start, chess960=True),
        render_draft('960-promotion', '1. b8=Q+ Kf7 2. g8=N+', 3, fen=promotion, chess960=True),
        render_draft('960-fools-mate', '1. f3 e5 2. g4 Qh4# {mate}', 4, '0-1', chess960_start, chess960=True),
        render_draft('960-san-disambiguation', ambiguous_moves, 9, fen=ambiguity, chess960=True),
    ]


def playout_draft(seed: int, game_id: str, chess960: bool, max_plies: int) -> Draft:
    rng = random.Random(f'{seed}:{game_id}')
    start = rng.choice([index for index in range(960) if index != 518]) if chess960 else None
    board = chess.Board() if start is None else chess.Board.from_chess960_pos(start)
    fen = None if start is None else board.shredder_fen()
    tokens: list[str] = []
    plies = 0
    while plies < max_plies and not board.is_game_over():
        moves = sorted(board.legal_moves, key=lambda move: board.uci(move, chess960=True))
        if rng.random() < 0.5:
            rare = [move for move in moves if move.promotion or board.is_castling(move)
                    or board.is_en_passant(move) or DISAMBIGUATION.fullmatch(board.san(move))]
            moves = rare or moves
        move = rng.choice(moves)
        if board.turn == chess.WHITE:
            tokens.append(f'{board.fullmove_number}.')
        tokens.append(board.san(move))
        board.push(move)
        plies += 1
        if plies % 11 == 0:
            tokens.append('{played line}')
    return render_draft(game_id, ' '.join(tokens), plies, board.result(), fen, chess960=chess960)


def render_draft(game_id: str, numbered_movetext: str, plies: int, result: str = '*',
                 fen: str | None = None, *, chess960: bool = False, annotator: str | None = None) -> Draft:
    headers = {'Event': game_id, 'Site': 'Local', 'Date': '2024.01.01', 'Round': '1',
               'White': 'Ada', 'Black': 'Grace', 'Result': result}
    if annotator is not None:
        headers['Annotator'] = annotator
    if fen is not None:
        headers['SetUp'] = '1'
        headers['FEN'] = fen
    if chess960:
        headers['Variant'] = 'Chess960'
    tags = '\n'.join(f'[{name} {json.dumps(value, ensure_ascii=False)}]' for name, value in headers.items())
    return Draft(game_id, f'{tags}\n\n{numbered_movetext} {result}\n', plies)


def drafts(seed: int) -> list[Draft]:
    result = curated_drafts()
    for chess960, label in [(False, 'standard'), (True, 'chess960')]:
        for index in range(1, 9):
            result.append(playout_draft(seed, f'{label}-{index:02}', chess960, max_plies=32))
    return result


def python_observation(draft: Draft) -> Observation:
    source = io.StringIO(draft.pgn)
    game = chess.pgn.read_game(source)
    if game is None or game.errors or chess.pgn.read_game(source) is not None:
        raise ValueError(f'expected one valid PGN game, got {game.errors if game else None}')

    board = game.board()
    initial_fen = board.fen(en_passant='fen')
    headers = dict(game.headers)
    headers.pop('SetUp', None)
    headers.pop('FEN', None)
    headers.pop('Variant', None)
    if initial_fen != chess.STARTING_FEN:
        headers['SetUp'] = '1'
        headers['FEN'] = initial_fen
    if board.chess960:
        headers['Variant'] = 'Chess960'

    plies: list[Ply] = []
    for node in game.mainline():
        move = node.move
        san = board.san(move)
        rook_uci = board.uci(move, chess960=True)
        castle = board.is_castling(move)
        if castle and board.chess960:
            castle_file = 'g' if board.is_kingside_castling(move) else 'c'
            king_uci = rook_uci[:2] + castle_file + rook_uci[1]
        else:
            king_uci = board.uci(move, chess960=False)
        if board.parse_san(san) != move or board.parse_uci(rook_uci) != move:
            raise ValueError(f'ply {len(plies) + 1}: reference did not round-trip {san}, {rook_uci}')
        en_passant = board.is_en_passant(move)
        board.push(move)
        plies.append(Ply(san=san, uci=king_uci, uci960=rook_uci, castle=castle,
                         afterFen=board.fen(en_passant='fen'),
                         comment=' '.join(filter(None, map(str.strip, node.comments))) or None,
                         enPassant=en_passant, legalEnPassant=board.has_legal_en_passant(),
                         nags=sorted(node.nags), variations=len(node.parent.variations) - 1))

    if len(plies) != draft.ply_count:
        raise ValueError(f'expected {draft.ply_count} plies, parsed {len(plies)}')
    return Observation(initialFen=initial_fen, headers=headers, plies=plies)


def kokopu_observations(corpus: list[Draft]) -> dict[str, dict]:
    helper = Path(__file__).with_name('notation_reference_kokopu.cjs')
    request = [{'id': draft.id, 'pgn': draft.pgn, 'plyCount': draft.ply_count} for draft in corpus]
    with tempfile.TemporaryDirectory(prefix='notation-kokopu-') as prefix:
        subprocess.run(['npm', 'install', '--prefix', prefix, '--ignore-scripts', '--no-save',
                        '--package-lock=false', '--no-audit', '--no-fund', KOKOPU],
                       stdout=sys.stderr, check=True, timeout=120)
        module = Path(prefix, 'node_modules', 'kokopu')
        response = subprocess.run(['node', str(helper), str(module)], input=json.dumps(request).encode('utf-8'),
                                  stdout=subprocess.PIPE, check=True, timeout=60)
    batch = json.loads(response.stdout)
    if not isinstance(batch, list):
        raise ValueError('Kokopu did not return a batch array')
    remaining = {draft.id for draft in corpus}
    by_id = {}
    for item in batch:
        if not isinstance(item, dict) or not isinstance(item.get('id'), str):
            raise ValueError(f'invalid Kokopu response {item!r}')
        game_id = item['id']
        if game_id not in remaining:
            raise ValueError(f'unexpected or duplicate Kokopu response for {game_id}')
        remaining.remove(game_id)
        by_id[game_id] = item
    if remaining:
        raise ValueError(f'missing Kokopu responses for {", ".join(sorted(remaining))}')
    return by_id


def differences(left: object, right: object, field: str = ''):
    if isinstance(left, dict) and isinstance(right, dict):
        for key in sorted(left.keys() | right.keys()):
            path = f'{field}.{key}' if field else key
            if key not in left or key not in right:
                yield path, left.get(key, '<missing>'), right.get(key, '<missing>')
            else:
                yield from differences(left[key], right[key], path)
    elif isinstance(left, list) and isinstance(right, list):
        if len(left) != len(right):
            yield 'ply count' if field == 'plies' else f'{field} count', len(left), len(right)
        for ply, (a, b) in enumerate(zip(left, right), 1):
            yield from differences(a, b, f'ply {ply}' if field == 'plies' else f'{field}[{ply - 1}]')
    elif type(left) is not type(right) or left != right:
        yield field or 'observation', left, right


def vote(draft: Draft, kokopu: dict) -> Observation | None:
    try:
        python = {'observation': python_observation(draft)}
    except ValueError as error:
        python = {'error': str(error)}
    kokopu = {key: value for key, value in kokopu.items() if key != 'id'}
    if 'observation' in python and set(kokopu) == {'observation'}:
        mismatches = list(differences(python['observation'], kokopu['observation']))
        if not mismatches:
            return python['observation']
    else:
        mismatches = [('game parse', python.get('error', 'accepted'), kokopu.get('error', kokopu.keys()))]
    for field, left, right in mismatches:
        print(f'{draft.id} {field} disagrees\n  python-chess: {left!r}\n  Kokopu: {right!r}', file=sys.stderr)
    print(draft.pgn, file=sys.stderr)
    return None


def coverage(draft: Draft, observed: Observation) -> Counter[str]:
    plies = observed['plies']
    headers = observed['headers']
    counts = Counter({f'result {headers["Result"]}': 1})
    counts['custom FEN start'] += 'FEN' in headers
    fens = [observed['initialFen'], *(ply['afterFen'] for ply in plies)]
    counts['inner-rook castling right'] += any(set(fen.split()[2]) & set('ABCDEFGHabcdefgh') for fen in fens)
    for ply in plies:
        san = ply['san'].rstrip('+#')
        if ply['castle']:
            counts['kingside castle' if san == 'O-O' else 'queenside castle'] += 1
            uci = ply['uci']
            counts['king-stays castle'] += uci[:2] == uci[2:]
            rook_to = ('f' if san == 'O-O' else 'd') + uci[1]
            counts['king-rook-swap castle'] += uci == ply['uci960'] and uci[:2] == rook_to
        counts['en-passant capture'] += ply['enPassant']
        counts['uncapturable double-push target'] += ply['afterFen'].split()[3] != '-' and not ply['legalEnPassant']
        counts['queen promotion'] += san.endswith('=Q')
        counts['underpromotion'] += san.endswith(('=N', '=B', '=R'))
        counts['check'] += ply['san'].endswith('+')
        counts['checkmate'] += ply['san'].endswith('#')
        counts['NAG'] += len(ply['nags'])
        counts['variation'] += ply['variations']
        if match := DISAMBIGUATION.fullmatch(san):
            prefix = match[1]
            kind = 'full-square' if len(prefix) == 2 else 'file' if prefix.isalpha() else 'rank'
            counts[f'{kind} disambiguation'] += 1

    # Kokopu exposes the joined comment but not the number of source segments.
    movetext = draft.pgn.split('\n\n', 1)[1]
    joined = Counter(' '.join(part.strip() for part in re.findall(r'\{([^}]+)\}', match[0]))
                     for match in ADJACENT_COMMENTS.finditer(movetext))
    comments = Counter(comment for ply in plies if (comment := ply['comment']) is not None)
    counts['adjacent comments joined'] += sum((joined & comments).values())
    return counts


def check_coverage(games: list[tuple[Draft, Observation]]) -> bool:
    standard: Counter[str] = Counter()
    chess960: Counter[str] = Counter()
    for draft, observed in games:
        counts = chess960 if 'Variant' in observed['headers'] else standard
        counts.update(coverage(draft, observed))

    floors = {
        'kingside castle': (2, 2), 'queenside castle': (1, 2),
        'king-stays castle': (0, 2), 'king-rook-swap castle': (0, 1), 'inner-rook castling right': (0, 1),
        'en-passant capture': (1, 1), 'uncapturable double-push target': (8, 8),
        'queen promotion': (1, 1), 'underpromotion': (1, 1), 'check': (2, 2), 'checkmate': (1, 1),
        'file disambiguation': (2, 2), 'rank disambiguation': (1, 1), 'full-square disambiguation': (1, 1),
        'custom FEN start': (2, 0), 'adjacent comments joined': (1, 1), 'NAG': (1, 1), 'variation': (1, 1),
        'result 1-0': (1, 1), 'result 0-1': (1, 1), 'result 1/2-1/2': (1, 1), 'result *': (2, 2),
    }
    print(f'{"Feature":<32}{"Standard":>11}{"Chess960":>11}  (observed / floor)', file=sys.stderr)
    sufficient = True
    for feature, (min_standard, min_960) in floors.items():
        observed = ((standard[feature], min_standard), (chess960[feature], min_960))
        regular, frc = (f'{count} / {floor}' if floor else '-' for count, floor in observed)
        below_floor = any(count < floor for count, floor in observed)
        short = '  BELOW FLOOR' if below_floor else ''
        print(f'{feature:<32}{regular:>11}{frc:>11}{short}', file=sys.stderr)
        sufficient &= not below_floor
    return sufficient


def fixture_row(draft: Draft, observed: Observation) -> bytes:
    row = dict(id=draft.id, pgn=draft.pgn, initialFen=observed['initialFen'],
               headers=dict(sorted(observed['headers'].items())),
               plies=[{key: ply[key] for key in FIXTURE_PLY_FIELDS} for ply in observed['plies']])
    return (json.dumps(row, ensure_ascii=False, separators=(',', ':')) + '\n').encode('utf-8')


def replace_fixture(destination: Path, rows: list[bytes]) -> None:
    with tempfile.TemporaryDirectory(prefix='.notation-reference-', dir=destination.parent) as directory:
        temporary = Path(directory, destination.name)
        temporary.write_bytes(b''.join(rows))
        temporary.replace(destination)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--seed', type=int, default=960)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()

    corpus = drafts(args.seed)
    try:
        kokopu = kokopu_observations(corpus)
    except (OSError, ValueError, subprocess.SubprocessError) as error:
        print(f'Could not read Kokopu batch: {error}', file=sys.stderr)
        return 1
    games = [(draft, observed) for draft in corpus if (observed := vote(draft, kokopu[draft.id])) is not None]
    accepted_plies = sum(len(observed['plies']) for _, observed in games)
    print(f'{len(games)}/{len(corpus)} games and {accepted_plies} plies agreed', file=sys.stderr)
    coverage_met = check_coverage(games)
    if len(games) != len(corpus) or not coverage_met:
        return 1
    rows = [fixture_row(draft, observed) for draft, observed in games]
    replace_fixture(args.output, rows)
    print(f'Wrote {sum(map(len, rows))} bytes to {args.output}', file=sys.stderr)
    return 0


if __name__ == '__main__':
    sys.exit(main())
