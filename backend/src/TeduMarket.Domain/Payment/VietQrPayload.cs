using System.Globalization;
using System.Text;

namespace TeduMarket.Domain.Payment;

/// <summary>Chuỗi nội dung Mã QR theo chuẩn VietQR (EMVCo, chuyển nhanh NAPAS tới số tài khoản) kèm số tiền và Nội dung chuyển khoản (FR-10).</summary>
public static class VietQrPayload
{
    public const int TransferContentMaxLength = 25;

    private const string _napasGuid = "A000000727";
    private const string _toAccountService = "QRIBFTTA";

    /// <summary>Dựng chuỗi QR; <paramref name="amount"/> là số nguyên đồng dương, <paramref name="transferContent"/> chỉ gồm ký tự ASCII in được, tối đa 25 ký tự.</summary>
    public static string Build(string bankBin, string accountNumber, decimal amount, string transferContent)
    {
        if (string.IsNullOrWhiteSpace(bankBin) || string.IsNullOrWhiteSpace(accountNumber))
        {
            throw new Common.DomainException("INVALID_PAYMENT_ACCOUNT", "Thiếu tài khoản nhận tiền");
        }

        if (amount <= 0 || amount != decimal.Truncate(amount))
        {
            throw new Common.DomainException("INVALID_AMOUNT", "Số tiền phải là số nguyên đồng lớn hơn 0");
        }

        if (string.IsNullOrEmpty(transferContent) || transferContent.Length > TransferContentMaxLength || transferContent.Any(character => character is < ' ' or > '~'))
        {
            throw new Common.DomainException("INVALID_TRANSFER_CONTENT", "Nội dung chuyển khoản không hợp lệ");
        }

        var beneficiary = Field("00", bankBin.Trim()) + Field("01", accountNumber.Trim());
        var merchantAccount = Field("00", _napasGuid) + Field("01", beneficiary) + Field("02", _toAccountService);
        var body = new StringBuilder()
            .Append(Field("00", "01"))
            .Append(Field("01", "12"))
            .Append(Field("38", merchantAccount))
            .Append(Field("53", "704"))
            .Append(Field("54", amount.ToString("0", CultureInfo.InvariantCulture)))
            .Append(Field("58", "VN"))
            .Append(Field("62", Field("08", transferContent)))
            .Append("6304")
            .ToString();
        return body + Crc16(body).ToString("X4", CultureInfo.InvariantCulture);
    }

    private static string Field(string id, string value) =>
        id + value.Length.ToString("00", CultureInfo.InvariantCulture) + value;

    // CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF) tính trên toàn chuỗi gồm cả "6304".
    private static int Crc16(string text)
    {
        var crc = 0xFFFF;
        foreach (var value in Encoding.ASCII.GetBytes(text))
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
