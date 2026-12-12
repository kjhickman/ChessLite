const { readFileSync } = require('node:fs');
const { Position, pgnRead } = require(process.argv[2]);

function xFen(position, nativeFen, move) {
    const fields = nativeFen.split(' ');
    if (position.variant() === 'chess960') {
        const castling = [];
        for (const [color, home] of [['w', '1'], ['b', '8']]) {
            const kingFile = position.kingSquare(color)[0];
            for (const [side, files] of [['k', 'hgfedcba'], ['q', 'abcdefgh']]) {
                const candidates = Array.from(files).filter(file => side === 'k' ? file > kingFile : file < kingFile);
                const right = candidates.find(file => position.effectiveCastling(color + file));
                if (right !== undefined) {
                    const outer = candidates.find(file => position.square(file + home) === color + 'r');
                    const flag = right === outer ? side : right;
                    castling.push(color === 'w' ? flag.toUpperCase() : flag);
                }
            }
        }
        fields[2] = castling.join('') || '-';
    }

    // PGN §16.1.3.4 records a double push even when no en passant capture is possible.
    let target = '-';
    if (move?.movingPiece() === 'p') {
        const fromRank = Number(move.from()[1]);
        const toRank = Number(move.to()[1]);
        if (Math.abs(fromRank - toRank) === 2) {
            target = move.from()[0] + (fromRank + toRank) / 2;
        }
    }
    if (fields[3] !== '-' && fields[3] !== target) {
        throw new Error(`Native en-passant ${fields[3]} disagrees with target ${target}`);
    }
    fields[3] = target;
    return fields.join(' ');
}

function observe({ pgn, plyCount }) {
    const database = pgnRead(pgn);
    if (database.gameCount() !== 1) {
        throw new Error('Expected one PGN game');
    }
    const game = database.game(0);
    const initial = game.initialPosition();
    const initialFen = xFen(initial, game.initialFEN());
    const headers = {
        Event: game.event(), Site: game.site(), Date: game.date().toPGNString(), Round: game.fullRound(),
        White: game.playerName('w'), Black: game.playerName('b'), Result: game.result(),
    };
    if (game.annotator() !== undefined) {
        headers.Annotator = game.annotator();
    }
    if (initialFen !== new Position().fen()) {
        headers.SetUp = '1';
        headers.FEN = initialFen;
    }
    if (game.variant() === 'chess960') {
        headers.Variant = 'Chess960';
    } else if (game.variant() !== 'regular') {
        throw new Error(`Unexpected variant ${game.variant()}`);
    }

    const plies = [];
    for (const node of game.nodes()) {
        const before = node.positionBefore();
        const san = node.notation();
        const move = before.notation(san, true);
        const uci960 = before.uci(move, true);
        const uciMove = before.uci(uci960, before.variant() === 'chess960');
        if (before.notation(uciMove) !== san || before.uci(uciMove, true) !== uci960) {
            throw new Error(`Ply ${plies.length + 1}: reference did not round-trip ${san}, ${uci960}`);
        }
        const after = node.position();
        const afterFen = xFen(after, node.fen(), move);
        plies.push({
            san,
            uci: move.from() + move.to() + (move.isPromotion() ? move.promotion() : ''),
            uci960,
            castle: move.isCastling(),
            afterFen,
            comment: node.comment()?.trim() || null,
            enPassant: move.isEnPassant(),
            legalEnPassant: afterFen.split(' ')[3] !== '-' && after.moves().some(candidate => candidate.isEnPassant()),
            nags: node.nags(),
            variations: node.variations().length,
        });
    }
    if (plies.length !== plyCount) {
        throw new Error(`Expected ${plyCount} plies, parsed ${plies.length}`);
    }
    return { initialFen, headers, plies };
}

const requests = JSON.parse(readFileSync(0, 'utf8'));
const responses = requests.map(request => {
    try {
        return { id: request.id, observation: observe(request) };
    } catch (error) {
        return { id: request.id, error: error.message ?? String(error) };
    }
});
process.stdout.write(JSON.stringify(responses));
