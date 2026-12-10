using QRCoder;

public static class QrGenerator
{
    public static byte[] GenerarQr(string contenido)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(
            contenido,
            QRCodeGenerator.ECCLevel.Q);

        var qrCode = new PngByteQRCode(qrData);

        return qrCode.GetGraphic(10);
    }
}