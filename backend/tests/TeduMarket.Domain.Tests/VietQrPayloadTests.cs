using TeduMarket.Domain.Common;
using TeduMarket.Domain.Payment;

namespace TeduMarket.Domain.Tests;

[Trait("Category", "Unit")]
public sealed class VietQrPayloadTests
{
    [Fact]
    public void Build_ValidInput_ContainsAmountAndTransferContentAndValidChecksum()
    {
        // Arrange
        var bankBin = "970422";

        // Act
        var payload = VietQrPayload.Build(bankBin, "0123456789", 290_000m, "ABCDEFGH23");

        // Assert
        Assert.StartsWith("000201010212", payload, StringComparison.Ordinal);
        Assert.Contains("5406290000", payload, StringComparison.Ordinal);
        Assert.Contains("62140810ABCDEFGH23", payload, StringComparison.Ordinal);
        Assert.Contains("0006970422" + "01100123456789", payload, StringComparison.Ordinal);
        Assert.Contains("5303704" + "5406290000" + "5802VN", payload, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_ValidInput_ChecksumMatchesBody()
    {
        // Arrange
        var payload = VietQrPayload.Build("970422", "0123456789", 100_000m, "ABCDEFGH23");

        // Act
        var body = payload[..^4];

        // Assert
        Assert.Equal(0x29B1, Crc("123456789")); // vector chuẩn CRC-16/CCITT-FALSE
        Assert.EndsWith("6304" + Crc(body).ToString("X4", System.Globalization.CultureInfo.InvariantCulture), payload, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1000.5)]
    public void Build_InvalidAmount_ThrowsInvalidAmount(double amount)
    {
        // Arrange
        var value = (decimal)amount;

        // Act
        void Act() => VietQrPayload.Build("970422", "0123456789", value, "ABCDEFGH23");

        // Assert
        Assert.Equal("INVALID_AMOUNT", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("TIẾNG VIỆT")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ")]
    public void Build_InvalidTransferContent_ThrowsInvalidTransferContent(string content)
    {
        // Arrange
        // Act
        void Act() => VietQrPayload.Build("970422", "0123456789", 1000m, content);

        // Assert
        Assert.Equal("INVALID_TRANSFER_CONTENT", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Theory]
    [InlineData("", "0123456789")]
    [InlineData("970422", " ")]
    public void Build_MissingAccount_ThrowsInvalidPaymentAccount(string bankBin, string accountNumber)
    {
        // Arrange
        // Act
        void Act() => VietQrPayload.Build(bankBin, accountNumber, 1000m, "ABCDEFGH23");

        // Assert
        Assert.Equal("INVALID_PAYMENT_ACCOUNT", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    [Fact]
    public void TransferContentFrom_LowercaseWithSpaces_ReturnsTrimmedUppercase()
    {
        // Arrange
        // Act
        var content = TransferContent.From(" abcd23efgh ");

        // Assert
        Assert.Equal("ABCD23EFGH", content);
    }

    [Fact]
    public void TransferContentFrom_BlankOrderCode_ThrowsInvalidOrder()
    {
        // Arrange
        // Act
        void Act() => TransferContent.From(" ");

        // Assert
        Assert.Equal("INVALID_ORDER", Assert.Throws<DomainException>(Act).ErrorCode);
    }

    private static int Crc(string text)
    {
        var crc = 0xFFFF;
        foreach (var value in System.Text.Encoding.ASCII.GetBytes(text))
        {
            crc ^= value << 8;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 0x8000) != 0 ? ((crc << 1) ^ 0x1021) & 0xFFFF : (crc << 1) & 0xFFFF;
            }
        }

        return crc;
    }
}
