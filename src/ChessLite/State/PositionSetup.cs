using System.Diagnostics.CodeAnalysis;

namespace ChessLite;

internal struct PositionSetup
{
    private const int MaxKingMoves = 8 + 2;
    private const int MaxPawnMoves = 3 * 4;
    private const int MaxKnightMoves = 8;
    private const int MaxBishopMoves = 13;
    private const int MaxRookMoves = 14;
    private const int MaxQueenMoves = MaxRookMoves + MaxBishopMoves;

    internal PieceBitboards Pieces;
    internal PlayerColor SideToMove;
    internal CastlingRights CastlingRights;
    internal Square WhiteKingsideRook;
    internal Square WhiteQueensideRook;
    internal Square BlackKingsideRook;
    internal Square BlackQueensideRook;
    internal Square EnPassantTarget;
    internal int HalfmoveClock;
    internal int FullmoveNumber;

    public PositionSetup()
    {
        WhiteKingsideRook = Square.h1;
        WhiteQueensideRook = Square.a1;
        BlackKingsideRook = Square.h8;
        BlackQueensideRook = Square.a8;
        EnPassantTarget = Square.None;
        FullmoveNumber = 1;
    }

    private static ReadOnlySpan<PieceKind> StandardBackRank =>
    [
        PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen,
        PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook,
    ];

    internal static PositionSetup CreateInitial() => CreateStart(StandardBackRank, StandardBackRank);

    internal static PositionSetup CreateStart(ReadOnlySpan<PieceKind> whiteBackRank, ReadOnlySpan<PieceKind> blackBackRank)
    {
        var setup = new PositionSetup { CastlingRights = CastlingLayout.AllRights };
        setup.PlaceBackRank(PlayerColor.White, whiteBackRank);
        setup.PlaceBackRank(PlayerColor.Black, blackBackRank);
        setup.Pieces[PieceType.WhitePawn] = Constants.Rank2;
        setup.Pieces[PieceType.BlackPawn] = Constants.Rank7;
        return setup;
    }

    private void PlaceBackRank(PlayerColor color, ReadOnlySpan<PieceKind> backRank)
    {
        var rank = color == PlayerColor.White ? 0 : 7;
        var kingside = color == PlayerColor.White ? CastlingRights.WhiteKingside : CastlingRights.BlackKingside;
        var rookRight = color == PlayerColor.White ? CastlingRights.WhiteQueenside : CastlingRights.BlackQueenside;
        for (var file = 0; file < backRank.Length; file++)
        {
            var square = SquareExtensions.FromRankFile(rank, file);
            Pieces[PieceType.Of(color, backRank[file])] |= Bitboard.Mask(square);
            if (backRank[file] == PieceKind.King)
            {
                rookRight = kingside;
            }
            else if (backRank[file] == PieceKind.Rook)
            {
                SetCastlingRook(rookRight, square);
            }
        }
    }

    internal void SetCastlingRook(CastlingRights right, Square rook)
    {
        switch (right)
        {
            case CastlingRights.WhiteKingside: WhiteKingsideRook = rook; break;
            case CastlingRights.WhiteQueenside: WhiteQueensideRook = rook; break;
            case CastlingRights.BlackKingside: BlackKingsideRook = rook; break;
            case CastlingRights.BlackQueenside: BlackQueensideRook = rook; break;
            default: throw new ArgumentOutOfRangeException(nameof(right));
        }
    }

    internal readonly PositionValidationError Validate()
    {
        var errors = PositionValidationError.None;
        var whiteKingCount = Pieces[PlayerColor.White, PieceKind.King].Count();
        var blackKingCount = Pieces[PlayerColor.Black, PieceKind.King].Count();
        if (whiteKingCount == 0) errors |= PositionValidationError.MissingWhiteKing;
        if (blackKingCount == 0) errors |= PositionValidationError.MissingBlackKing;
        if (whiteKingCount > 1) errors |= PositionValidationError.MultipleWhiteKings;
        if (blackKingCount > 1) errors |= PositionValidationError.MultipleBlackKings;

        if (Pieces.HasOverlap) errors |= PositionValidationError.OverlappingPieces;
        if (!HasValidPieceCounts()) errors |= PositionValidationError.InvalidPieceCounts;
        var pawns = Pieces[PlayerColor.White, PieceKind.Pawn] | Pieces[PlayerColor.Black, PieceKind.Pawn];
        if ((pawns & (Constants.Rank1 | Constants.Rank8)).IsNotEmpty()) errors |= PositionValidationError.PawnsOnBackRank;
        if (!HasValidCastlingRights()) errors |= PositionValidationError.InvalidCastlingRights;
        if (!HasValidEnPassantTarget()) errors |= PositionValidationError.InvalidEnPassantTarget;
        if (HalfmoveClock < 0) errors |= PositionValidationError.InvalidHalfmoveClock;
        if (FullmoveNumber < 1) errors |= PositionValidationError.InvalidFullmoveNumber;
        return errors;
    }

    internal readonly Position Build()
    {
        if (!TryBuild(out var position, out var errors))
        {
            throw new PositionValidationException(errors);
        }

        return position;
    }

    internal readonly bool TryBuild(
        [NotNullWhen(true)] out Position? position,
        out PositionValidationError errors)
    {
        errors = Validate();
        if (errors != PositionValidationError.None)
        {
            position = null;
            return false;
        }

        position = BuildUnchecked();
        if (LegalMoveUpperBound() > Move.MaxLegalMoves && CountLegalMoves(position) > Move.MaxLegalMoves)
        {
            errors = PositionValidationError.TooManyLegalMoves;
            position = null;
            return false;
        }

        return true;
    }

    internal readonly int LegalMoveUpperBound()
    {
        var side = SideToMove;
        return MaxKingMoves
            + MaxPawnMoves * Pieces[side, PieceKind.Pawn].Count()
            + MaxKnightMoves * Pieces[side, PieceKind.Knight].Count()
            + MaxBishopMoves * Pieces[side, PieceKind.Bishop].Count()
            + MaxRookMoves * Pieces[side, PieceKind.Rook].Count()
            + MaxQueenMoves * Pieces[side, PieceKind.Queen].Count();
    }

    private static int CountLegalMoves(Position position)
    {
        Span<Move> legalMoves = stackalloc Move[MoveGeneration.MaxPseudoLegalMoves];
        return MoveGeneration.GenerateLegalMoves(position, legalMoves);
    }

    internal readonly bool TryInitialize(Position position)
    {
        if (Validate() != PositionValidationError.None)
        {
            return false;
        }

        if (LegalMoveUpperBound() <= Move.MaxLegalMoves)
        {
            position.Initialize(in this);
            return true;
        }

        if (!TryBuild(out var built, out _))
        {
            return false;
        }

        position.CopyFrom(built);
        return true;
    }

    internal readonly Position BuildUnchecked()
    {
        var position = new Position(initializeStartingPosition: false);
        position.Initialize(in this);
        return position;
    }

    private readonly bool HasValidPieceCounts()
    {
        return HasValidPieceCounts(PlayerColor.White) && HasValidPieceCounts(PlayerColor.Black);
    }

    private readonly bool HasValidPieceCounts(PlayerColor color)
    {
        var pawnCount = Pieces[color, PieceKind.Pawn].Count();
        var minimumPromotions = Math.Max(0, Pieces[color, PieceKind.Knight].Count() - 2)
            + Math.Max(0, Pieces[color, PieceKind.Bishop].Count() - 2)
            + Math.Max(0, Pieces[color, PieceKind.Rook].Count() - 2)
            + Math.Max(0, Pieces[color, PieceKind.Queen].Count() - 1);
        return pawnCount <= 8 && minimumPromotions <= 8 - pawnCount;
    }

    private readonly bool HasValidCastlingRights()
    {
        if ((CastlingRights & ~CastlingLayout.AllRights) != CastlingRights.None)
        {
            return false;
        }

        return HasValidCastlingRook(CastlingRights.WhiteKingside, WhiteKingsideRook)
            && HasValidCastlingRook(CastlingRights.WhiteQueenside, WhiteQueensideRook)
            && HasValidCastlingRook(CastlingRights.BlackKingside, BlackKingsideRook)
            && HasValidCastlingRook(CastlingRights.BlackQueenside, BlackQueensideRook);
    }

    private readonly bool HasValidCastlingRook(CastlingRights right, Square rook)
    {
        if (!CastlingRights.ContainsAny(right))
        {
            return true;
        }

        var color = PlayerColor.FromIsWhite(CastlingLayout.WhiteRights.ContainsAny(right));
        Bitboard backRank = color == PlayerColor.White ? Constants.Rank1 : Constants.Rank8;
        if (!rook.IsValid() || !(Pieces[color, PieceKind.Rook] & backRank).Intersects(rook))
        {
            return false;
        }

        var rookMask = Bitboard.Mask(rook);
        Bitboard lowerFiles = rookMask - 1;
        var isKingside = right is CastlingRights.WhiteKingside or CastlingRights.BlackKingside;
        var kingFiles = isKingside ? lowerFiles : ~(lowerFiles | rookMask);
        return (Pieces[color, PieceKind.King] & backRank & kingFiles).IsNotEmpty();
    }

    private readonly bool HasValidEnPassantTarget()
    {
        if (EnPassantTarget == Square.None)
        {
            return true;
        }
        if (!EnPassantTarget.IsValid() || HalfmoveClock != 0)
        {
            return false;
        }

        var expectedRank = SideToMove == PlayerColor.White ? 5 : 2;
        if (EnPassantTarget.GetRank() != expectedRank)
        {
            return false;
        }

        var occupied = Pieces.Occupied;
        var pushedTo = SideToMove == PlayerColor.White ? EnPassantTarget - 8 : EnPassantTarget + 8;
        var pushedFrom = SideToMove == PlayerColor.White ? EnPassantTarget + 8 : EnPassantTarget - 8;
        var movedPawns = Pieces[SideToMove.Opponent(), PieceKind.Pawn];
        return !occupied.Intersects(EnPassantTarget)
            && movedPawns.Intersects(pushedTo)
            && !occupied.Intersects(pushedFrom);
    }
}
