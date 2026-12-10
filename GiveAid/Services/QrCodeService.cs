using QRCoder;

namespace GiveAid.Web.Services;

// Generates crisp SVG and PNG QR codes locally using QRCoder (no external API required)
public interface IQrCodeService
{
    string GenerateSvg(string payload, int pixelsPerModule = 6);
    byte[] GeneratePng(string payload, int pixelsPerModule = 10);
}

public class QrCodeService : IQrCodeService
{
    public string GenerateSvg(string payload, int pixelsPerModule = 6)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var qrCode = new SvgQRCode(data);
        return qrCode.GetGraphic(pixelsPerModule, "#2b0914", "#ffffff", drawQuietZones: true);
    }

    public byte[] GeneratePng(string payload, int pixelsPerModule = 10)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        var qrCode = new PngByteQRCode(data);
        return qrCode.GetGraphic(pixelsPerModule, new byte[] { 43, 9, 20 }, new byte[] { 255, 255, 255 }, drawQuietZones: true);
    }
}