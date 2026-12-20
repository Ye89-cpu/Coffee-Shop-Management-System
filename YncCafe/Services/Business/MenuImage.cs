using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace CoffeeShopTestDb.Services.Business;

internal static class MenuImage
{
    public static async Task<byte[]> ConvertAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is < 1 or > 5242880) throw new InvalidDataException();
        using var input = file.OpenReadStream();
        using var memory = new MemoryStream((int)file.Length);
        await input.CopyToAsync(memory, ct);
        ct.ThrowIfCancellationRequested();
        using var data = SKData.CreateCopy(memory.ToArray());
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException();
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            throw new InvalidDataException();
        var w = codec.Info.Width;
        var h = codec.Info.Height;
        if (w is < 1 or > 6000 || h is < 1 or > 6000 || (long)w * h > 16000000)
            throw new InvalidDataException();

        using var pixels = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
        if (codec.GetPixels(pixels.Info, pixels.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException();
        ct.ThrowIfCancellationRequested();
        using var image = SKImage.FromBitmap(pixels);
        double scale = Math.Min(1d, 1200d / Math.Max(w,h));
        int width = Math.Max(1,(int)Math.Round(w*scale));
        int height = Math.Max(1,(int)Math.Round(h*scale));
        // EXIF orientation values 5–8 exchange the output axes.
        int orientation = (int)codec.EncodedOrigin;
        bool swap = orientation is >= 5 and <= 8;
        using var result = new SKBitmap(swap ? height : width, swap ? width : height,
            SKColorType.Rgba8888, SKAlphaType.Opaque);
        using (var canvas = new SKCanvas(result))
        {
            canvas.Clear(SKColors.White);
            canvas.Translate(result.Width/2f, result.Height/2f);
            switch (orientation)
            {
                case 2: canvas.Scale(-1,1); break;
                case 3: canvas.RotateDegrees(180); break;
                case 4: canvas.Scale(1,-1); break;
                case 5: canvas.RotateDegrees(90); canvas.Scale(1,-1); break;
                case 6: canvas.RotateDegrees(90); break;
                case 7: canvas.RotateDegrees(90); canvas.Scale(-1,1); break;
                case 8: canvas.RotateDegrees(-90); break;
            }
            var rect = new SKRect(-width/2f,-height/2f,width/2f,height/2f);
            canvas.DrawImage(image,rect,new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            canvas.Flush();
        }
        using var jpeg = result.Encode(SKEncodedImageFormat.Jpeg,84) ?? throw new InvalidDataException();
        return jpeg.ToArray();
    }
}
