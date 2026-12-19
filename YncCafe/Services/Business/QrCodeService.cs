
using System.Security.Cryptography;
using QRCoder;

namespace CoffeeShopTestDb.Services.Business
{
    public class QrCodeService
    {
        // Generate unique QR token
        public string GenerateToken()
        {
            byte[] bytes =
                RandomNumberGenerator.GetBytes(32);

            return Convert.ToHexString(bytes);
        }

        // Generate QR Code PNG image
        public byte[] GenerateQrCode(string url)
        {
            using var generator =
                new QRCodeGenerator();

            using var qrCodeData =
                generator.CreateQrCode(
                    url,
                    QRCodeGenerator.ECCLevel.Q
                );

            using var qrCode =
                new PngByteQRCode(qrCodeData);

            return qrCode.GetGraphic(10);
        }
    }
}
