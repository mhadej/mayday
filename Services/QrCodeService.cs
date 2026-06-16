using QRCoder;

namespace Mayday.Services;

public class QrCodeService
{
    public string RenderSvg(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var qr = new SvgQRCode(data);
        return qr.GetGraphic(5);
    }
}
