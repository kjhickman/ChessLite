using System.Runtime.CompilerServices;
using ChessLite.Primitives;

namespace ChessLite.Movement;

/// <summary>
/// Represents a chess move with all associated metadata packed into a single integer for efficiency.
/// </summary>
/// <remarks>
/// This struct uses bit packing to store all move information in a single 32-bit integer,
/// making it efficient for move generation and storage in transposition tables.
/// </remarks>
public readonly struct Move : IEquatable<Move>
{
    /// <summary>
    /// The largest number of legal moves a position can have.
    /// A span of this length holds everything a legal move writer produces.
    /// </summary>
    public const int MaxLegalMoves = 218;

    /// <summary>
    /// The internal packed representation of the move.
    ///
    /// Bit layout (from least-significant to most-significant bits):
    /// - Bits 0-5:   Source square index (0 to 63)
    /// - Bits 6-11:  Target square index (0 to 63)
    /// - Bits 12-15: Promoted piece type, colored (0 when not a promotion)
    /// - Bits 16-19: Piece type (0-11)
    /// - Bits 20-23: Captured piece type (0-11, 0 when not a capture)
    /// - Bit 24:     Unused
    /// - Bits 25-27: Move type
    /// - Bits 28-30: Castling rook file XOR its standard file, h short or a long (0 when not a castle)
    /// </summary>
    private readonly int _packed;

    private const int TargetSquareOffset = 6;
    private const int PromotedPieceTypeOffset = 12;
    private const int PieceTypeOffset = 16;
    private const int CapturedPieceTypeOffset = 20;
    private const int CapturedPieceTypeMask = 0xF << CapturedPieceTypeOffset;
    private const int MoveTypeOffset = 25;
    private const int CastlingRookFileOffset = 28;

    private const int RankBits = 0x38;
    private const int ShortCastleStandardRookFile = 7;
    private const int ShortCastleKingFile = 6;
    private const int ShortCastleRookFile = 5;
    private const int LongCastleStandardRookFile = 0;
    private const int LongCastleKingFile = 2;
    private const int LongCastleRookFile = 3;

    /// <summary>
    /// Gets the source square of the move.
    /// </summary>
    public Square From => (Square)(_packed & 0x3F);

    /// <summary>
    /// Gets the target square of the move.
    /// </summary>
    public Square To => (Square)((_packed >> TargetSquareOffset) & 0x3F);

    /// <summary>
    /// Gets the piece type that a pawn promotes to. Returns <see cref="Primitives.PromotedPieceType.None"/> if not a promotion.
    /// </summary>
    public PromotedPieceType PromotedPieceType
    {
        get
        {
            var promotion = (_packed >> PromotedPieceTypeOffset) & 0xF;
            return (PromotedPieceType)(((PieceType)promotion).IsBlack() ? promotion - 6 : promotion);
        }
    }

    /// <summary>
    /// Gets the colored piece type a pawn promotes to, or <see cref="Primitives.PieceType.None"/> if not a promotion.
    /// </summary>
    internal PieceType PromotionPieceType => (PieceType)((_packed >> PromotedPieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets the type of piece being moved.
    /// </summary>
    public PieceType PieceType => (PieceType)((_packed >> PieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets the type of piece being captured. Returns <see cref="Primitives.PieceType.None"/> if not a capture.
    /// </summary>
    public PieceType CapturedPieceType => (PieceType)((_packed >> CapturedPieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets a value indicating whether this move captures an opponent's piece,
    /// which holds exactly when <see cref="CapturedPieceType"/> is not <see cref="Primitives.PieceType.None"/>.
    /// </summary>
    public bool IsCapture => (_packed & CapturedPieceTypeMask) != 0;

    /// <summary>
    /// Gets the special move type (castling, en passant, double pawn push, or none).
    /// </summary>
    public SpecialMoveType SpecialMoveType => (SpecialMoveType)((_packed >> MoveTypeOffset) & 0x7);

    internal PieceType PlacedPieceType
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => PromotionPieceType == PieceType.None ? PieceType : PromotionPieceType;
    }

    /// <summary>
    /// Gets the square of the captured piece. Differs from <see cref="To"/> only for en passant.
    /// Meaningful only when <see cref="IsCapture"/> is <c>true</c>; for a non-capture it returns <see cref="To"/>.
    /// </summary>
    public Square CaptureSquare
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => SpecialMoveType == SpecialMoveType.EnPassant ? (Square)((int)To ^ 8) : To;
    }

    internal bool IsCastleAmbiguousBySquares =>
        SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle
        && Math.Abs(To.GetFile() - From.GetFile()) < 2;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal (Square From, Square To) GetCastlingRookSquares()
    {
        var rank = _packed & RankBits;
        var encodedRookFile = (_packed >> CastlingRookFileOffset) & 0x7;
        return SpecialMoveType == SpecialMoveType.ShortCastle
            ? ((Square)(rank | (encodedRookFile ^ ShortCastleStandardRookFile)), (Square)(rank | ShortCastleRookFile))
            : ((Square)(rank | (encodedRookFile ^ LongCastleStandardRookFile)), (Square)(rank | LongCastleRookFile));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Move"/> struct with all move details.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="promotedPieceType">The piece type to promote to, or <see cref="PromotedPieceType.None"/>.</param>
    /// <param name="pieceType">The type of piece being moved.</param>
    /// <param name="capturedPieceType">The type of piece being captured, or <see cref="PieceType.None"/> for a move that captures nothing.</param>
    /// <param name="moveType">The special move type, if any.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Move(Square from, Square to, PromotedPieceType promotedPieceType, PieceType pieceType,
        PieceType capturedPieceType, SpecialMoveType moveType)
    {
        var promotion = promotedPieceType == PromotedPieceType.None
            ? 0
            : (int)promotedPieceType + (pieceType.IsBlack() ? 6 : 0);
        _packed = (int)from | ((int)to << TargetSquareOffset) | (promotion << PromotedPieceTypeOffset) |
                  ((int)pieceType << PieceTypeOffset) | ((int)capturedPieceType << CapturedPieceTypeOffset) |
                  ((int)moveType << MoveTypeOffset);
    }

    /// <summary>
    /// Determines whether two moves are equal.
    /// </summary>
    /// <param name="left">The first move to compare.</param>
    /// <param name="right">The second move to compare.</param>
    /// <returns><c>true</c> if the moves are equal; otherwise, <c>false</c>.</returns>
    public static bool operator ==(Move left, Move right) => left.Equals(right);

    /// <summary>
    /// Determines whether two moves are not equal.
    /// </summary>
    /// <param name="left">The first move to compare.</param>
    /// <param name="right">The second move to compare.</param>
    /// <returns><c>true</c> if the moves are not equal; otherwise, <c>false</c>.</returns>
    public static bool operator !=(Move left, Move right) => !(left == right);

    /// <inheritdoc />
    public bool Equals(Move other) => _packed == other._packed;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Move other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => _packed;

    /// <summary>
    /// Returns the move in UCI (Universal Chess Interface) notation.
    /// </summary>
    /// <returns>A string in the format "e2e4" or "e7e8q" for promotions.</returns>
    public override string ToString() => Parsing.Uci.Format(this, chess960: false);

    /// <summary>
    /// Gets a null move, used for null move pruning in search algorithms.
    /// </summary>
    public static Move NullMove => new(0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Move(int packed)
    {
        _packed = packed;
    }

    /// <summary>
    /// Creates a quiet (non-capturing) move.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="pieceType">The type of piece being moved.</param>
    /// <returns>A new quiet move.</returns>
    public static Move CreateQuiet(Square from, Square to, PieceType pieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.None);
    }

    /// <summary>
    /// Creates a capturing move.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="pieceType">The type of piece being moved.</param>
    /// <param name="capturedPieceType">The type of piece being captured.</param>
    /// <returns>A new capture move.</returns>
    public static Move CreateCapture(Square from, Square to, PieceType pieceType, PieceType capturedPieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, capturedPieceType, SpecialMoveType.None);
    }

    /// <summary>
    /// Creates a pawn promotion move without capture.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="pieceType">The type of pawn being promoted.</param>
    /// <param name="promotedPieceType">The piece type to promote to.</param>
    /// <returns>A new promotion move.</returns>
    public static Move CreatePromotion(Square from, Square to, PieceType pieceType, PromotedPieceType promotedPieceType)
    {
        return new Move(from, to, promotedPieceType, pieceType, PieceType.None, SpecialMoveType.None);
    }

    /// <summary>
    /// Creates a pawn promotion move with capture.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="pieceType">The type of pawn being promoted.</param>
    /// <param name="capturedPieceType">The type of piece being captured.</param>
    /// <param name="promotedPieceType">The piece type to promote to.</param>
    /// <returns>A new promotion capture move.</returns>
    public static Move CreatePromotion(Square from, Square to, PieceType pieceType, PieceType capturedPieceType, PromotedPieceType promotedPieceType)
    {
        return new Move(from, to, promotedPieceType, pieceType, capturedPieceType, SpecialMoveType.None);
    }

    /// <summary>
    /// Creates an en passant capture move.
    /// </summary>
    /// <param name="from">The source square of the capturing pawn.</param>
    /// <param name="to">The target square (where the pawn lands).</param>
    /// <param name="isWhite">Whether the capturing pawn is white.</param>
    /// <returns>A new en passant move.</returns>
    public static Move CreateEnPassant(Square from, Square to, bool isWhite) => CreateEnPassant(from, to, PlayerColor.FromIsWhite(isWhite));

    /// <summary>
    /// Creates an en passant capture move.
    /// </summary>
    /// <param name="from">The source square of the capturing pawn.</param>
    /// <param name="to">The target square (where the pawn lands).</param>
    /// <param name="color">The color of the capturing pawn.</param>
    /// <returns>A new en passant move.</returns>
    public static Move CreateEnPassant(Square from, Square to, PlayerColor color)
    {
        var isWhite = color == PlayerColor.White;
        var pieceType = isWhite ? PieceType.WhitePawn : PieceType.BlackPawn;
        var capturedPieceType = isWhite ? PieceType.BlackPawn : PieceType.WhitePawn;
        return new Move(from, to, PromotedPieceType.None, pieceType, capturedPieceType, SpecialMoveType.EnPassant);
    }

    /// <summary>
    /// Creates a kingside (short) castling move.
    /// </summary>
    /// <param name="isWhite">Whether the castling side is white.</param>
    /// <returns>A new short castle move.</returns>
    public static Move CreateShortCastle(bool isWhite) => CreateShortCastle(PlayerColor.FromIsWhite(isWhite));

    /// <summary>
    /// Creates a kingside (short) castling move.
    /// </summary>
    /// <param name="color">The color of the castling side.</param>
    /// <returns>A new short castle move.</returns>
    public static Move CreateShortCastle(PlayerColor color)
    {
        var isWhite = color == PlayerColor.White;
        var pieceType = isWhite ? PieceType.WhiteKing : PieceType.BlackKing;
        var from = isWhite ? Square.e1 : Square.e8;
        var to = isWhite ? Square.g1 : Square.g8;
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.ShortCastle);
    }

    /// <summary>
    /// Creates a queenside (long) castling move.
    /// </summary>
    /// <param name="isWhite">Whether the castling side is white.</param>
    /// <returns>A new long castle move.</returns>
    public static Move CreateLongCastle(bool isWhite) => CreateLongCastle(PlayerColor.FromIsWhite(isWhite));

    /// <summary>
    /// Creates a queenside (long) castling move.
    /// </summary>
    /// <param name="color">The color of the castling side.</param>
    /// <returns>A new long castle move.</returns>
    public static Move CreateLongCastle(PlayerColor color)
    {
        var isWhite = color == PlayerColor.White;
        var pieceType = isWhite ? PieceType.WhiteKing : PieceType.BlackKing;
        var from = isWhite ? Square.e1 : Square.e8;
        var to = isWhite ? Square.c1 : Square.c8;
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.LongCastle);
    }

    internal static Move CreateCastle(Square kingFrom, Square rookFrom)
    {
        var pieceType = kingFrom.GetRank() == 0 ? PieceType.WhiteKing : PieceType.BlackKing;
        var rank = (int)kingFrom & RankBits;
        var isShort = rookFrom > kingFrom;
        var kingTo = (Square)(rank | (isShort ? ShortCastleKingFile : LongCastleKingFile));
        var moveType = isShort ? SpecialMoveType.ShortCastle : SpecialMoveType.LongCastle;
        var encodedRookFile = rookFrom.GetFile() ^ (isShort ? ShortCastleStandardRookFile : LongCastleStandardRookFile);
        var castle = new Move(kingFrom, kingTo, PromotedPieceType.None, pieceType, PieceType.None, moveType);
        return new Move(castle._packed | (encodedRookFile << CastlingRookFileOffset));
    }

    /// <summary>
    /// Creates a double pawn push move (pawn moving two squares from starting position).
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The target square.</param>
    /// <param name="pieceType">The type of pawn being moved.</param>
    /// <returns>A new double pawn push move.</returns>
    public static Move CreateDoublePawnPush(Square from, Square to, PieceType pieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.DoublePawnPush);
    }
}
