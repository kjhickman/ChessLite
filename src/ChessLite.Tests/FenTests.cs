using ChessLite.Parsing;

namespace ChessLite.Tests;

public class FenTests
{
    [Test]
    public async Task TryParse_ValidFen_ExposesPositionWithoutNullCheck()
    {
        if (!Fen.TryParse(Constants.StartingPosition, out var position))
        {
            throw new InvalidOperationException("Expected the starting position to parse.");
        }

        await Assert.That(position.SideToMove).IsEqualTo(PlayerColor.White);
    }

    [Test]
    public async Task Format_Position_ReturnsFullFen()
    {
        const string fen = KnownFens.Initial;
        var position = Fen.Parse(fen);

        var writtenFen = Fen.Format(position);

        await Assert.That(writtenFen).IsEqualTo(fen);
    }

    [Test]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w Kq - 0 1")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R b Qk - 0 1")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w - - 0 1")]
    [Arguments("r3k1rr/8/8/8/8/8/8/RR2K2R w KQkq - 0 1")]
    [Arguments(KnownFens.Kiwipete)]
    public async Task Format_OrthodoxCastlingRights_WritesTheParsedFen(string fen)
    {
        var position = Fen.Parse(fen);

        await Assert.That(Fen.Format(position)).IsEqualTo(fen);
    }

    [Test]
    public async Task ParseFen_DoesNotOverflow()
    {
        var position = Fen.Parse(Constants.StartingPosition);

        await Assert.That(position.WhitePawns.IsEmpty()).IsFalse();
    }

    [Test]
    [Arguments("8/8/8/8/8/8/8 w - - 0 1")]
    [Arguments("9/8/8/8/8/8/8/8 w - - 0 1")]
    [Arguments("71/8/8/8/8/8/8/8 w - - 0 1")]
    [Arguments("8/8/8/8/8/8/8/8 w KK - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K1RR w KH - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K1RR w HG - 0 1")]
    [Arguments("rr2k3/8/8/8/8/8/8/4K3 w qb - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K2R w I - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K2R w K- - 0 1")]
    [Arguments("8/8/8/8/8/8/8/7X w - - 0 1")]
    public async Task TryParseBuilder_WhenFenSyntaxIsInvalid_ReturnsFalse(string fen)
    {
        var parsed = Fen.TryParseBuilder(fen, out var builder);

        await Assert.That(parsed).IsFalse();
        await Assert.That(builder).IsNull();
    }

    [Test]
    [Arguments("", "has an invalid piece placement")]
    [Arguments("4k3/8/8/8/8/8/8 w - - 0 1", "has an invalid piece placement")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 x - - 0 1", "has an invalid side to move")]
    [Arguments("4k3/8/8/8/8/8/8/4K3", "has an invalid side to move")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w KX - 0 1", "has invalid castling rights")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w", "has invalid castling rights")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - e9 0 1", "has an invalid en passant target")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w -", "has an invalid en passant target")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - x 1", "has an invalid halfmove clock")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - 0 0x", "has an invalid fullmove number")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - 0 1 extra", "has text after the fullmove number")]
    public async Task Parse_WhenFenSyntaxIsInvalid_ThrowsFormatExceptionNamingTheField(string fen, string reason)
    {
        var exception = Assert.Throws<FormatException>(() => Fen.Parse(fen));
        var builderException = Assert.Throws<FormatException>(() => Fen.ParseBuilder(fen));

        await Assert.That(exception.Message).IsEqualTo($"FEN '{fen}' {reason}.");
        await Assert.That(builderException.Message).IsEqualTo(exception.Message);
    }

    [Test]
    public async Task ParseBuilder_WhenPositionIsStructurallyInvalid_ReturnsDiagnosticBuilder()
    {
        const string fen = "8/8/8/8/8/8/8/8 w - - 0 1";

        var parsed = Fen.TryParseBuilder(fen, out var builder);
        var parsedPosition = Fen.TryParse(fen, out var position);

        await Assert.That(parsed).IsTrue();
        await Assert.That(builder).IsNotNull();
        await Assert.That(builder!.Validate()).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
        await Assert.That(parsedPosition).IsFalse();
        await Assert.That(position).IsNull();
    }

    [Test]
    public async Task Parse_WhenPositionIsStructurallyInvalid_ThrowsValidationException()
    {
        const string fen = "8/8/8/8/8/8/8/8 w - - 0 1";

        var exception = Assert.Throws<PositionValidationException>(() => Fen.Parse(fen));

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }
}
