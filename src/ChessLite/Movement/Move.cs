using System.Runtime.CompilerServices;

namespace ChessLite;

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

    private readonly int _packed;

    private const int TargetSquareOffset = 6;
    private const int PromotedPieceTypeOffset = 12;
    private const int PieceTypeOffset = 16;
    private const int CapturedPieceTypeOffset = 20;
    private const int CapturedPieceTypeMask = 0xF << CapturedPieceTypeOffset;
    private const int MoveTypeOffset = 24;
    private const int CastlingRookFileOffset = 27;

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
    /// Gets the piece type that a pawn promotes to. Returns <see cref="ChessLite.PromotedPieceType.None"/> if not a promotion.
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
    /// Gets the colored piece type a pawn promotes to, or <see cref="ChessLite.PieceType.None"/> if not a promotion.
    /// </summary>
    internal PieceType PromotionPieceType => (PieceType)((_packed >> PromotedPieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets the type of piece being moved.
    /// </summary>
    public PieceType PieceType => (PieceType)((_packed >> PieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets the type of piece being captured. Returns <see cref="ChessLite.PieceType.None"/> if not a capture.
    /// </summary>
    public PieceType CapturedPieceType => (PieceType)((_packed >> CapturedPieceTypeOffset) & 0xF);

    /// <summary>
    /// Gets a value indicating whether this move captures an opponent's piece,
    /// which holds exactly when <see cref="CapturedPieceType"/> is not <see cref="ChessLite.PieceType.None"/>.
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Move(Square from, Square to, PromotedPieceType promotedPieceType, PieceType pieceType,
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
    /// Returns the move in standard UCI (Universal Chess Interface) notation.
    /// </summary>
    /// <returns>UCI text such as <c>e2e4</c>, <c>e7e8q</c> for a promotion, or <c>0000</c> for a null move.</returns>
    /// <remarks>
    /// Writes a castle as the king's square followed by its destination, such as <c>e1g1</c>, even in a Chess960 game.
    /// An engine with the <c>UCI_Chess960</c> option on expects the castling rook's square instead, which
    /// <see cref="Parsing.Uci.Format(Move, bool)"/> writes when <c>chess960</c> is <see langword="true"/>.
    /// </remarks>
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

    internal static Move CreateQuiet(Square from, Square to, PieceType pieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.None);
    }

    internal static Move CreateCapture(Square from, Square to, PieceType pieceType, PieceType capturedPieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, capturedPieceType, SpecialMoveType.None);
    }

    internal static Move CreatePromotion(Square from, Square to, PieceType pieceType, PromotedPieceType promotedPieceType)
    {
        return new Move(from, to, promotedPieceType, pieceType, PieceType.None, SpecialMoveType.None);
    }

    internal static Move CreatePromotion(Square from, Square to, PieceType pieceType, PieceType capturedPieceType, PromotedPieceType promotedPieceType)
    {
        return new Move(from, to, promotedPieceType, pieceType, capturedPieceType, SpecialMoveType.None);
    }

    internal static Move CreateEnPassant(Square from, Square to, PlayerColor color)
    {
        var isWhite = color == PlayerColor.White;
        var pieceType = isWhite ? PieceType.WhitePawn : PieceType.BlackPawn;
        var capturedPieceType = isWhite ? PieceType.BlackPawn : PieceType.WhitePawn;
        return new Move(from, to, PromotedPieceType.None, pieceType, capturedPieceType, SpecialMoveType.EnPassant);
    }

    internal static Move CreateShortCastle(PlayerColor color)
    {
        var isWhite = color == PlayerColor.White;
        var pieceType = isWhite ? PieceType.WhiteKing : PieceType.BlackKing;
        var from = isWhite ? Square.e1 : Square.e8;
        var to = isWhite ? Square.g1 : Square.g8;
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.ShortCastle);
    }

    internal static Move CreateLongCastle(PlayerColor color)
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

    internal static Move CreateDoublePawnPush(Square from, Square to, PieceType pieceType)
    {
        return new Move(from, to, PromotedPieceType.None, pieceType, PieceType.None, SpecialMoveType.DoublePawnPush);
    }
}
