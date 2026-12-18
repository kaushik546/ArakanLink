using SkiaSharp;

namespace ArakanLink.Infrastructure.Services;

public class ImageCleanupService
{
    public Task<byte[]> CleanForOcrAsync(byte[] rawImageBytes, float contrast = 1.25f, int maxWidth = 1600)
    {
        return Task.Run(() => CleanForOcr(rawImageBytes, contrast, maxWidth));
    }

    public byte[] CleanForOcr(byte[] rawImageBytes, float contrast = 1.25f, int maxWidth = 1600)
    {
        if (rawImageBytes is null || rawImageBytes.Length == 0)
        {
            return rawImageBytes ?? [];
        }

        using var inputBitmap = SKBitmap.Decode(rawImageBytes);
        if (inputBitmap is null)
        {
            return rawImageBytes;
        }

        int targetWidth = inputBitmap.Width;
        int targetHeight = inputBitmap.Height;

        if (targetWidth > maxWidth)
        {
            float scale = (float)maxWidth / targetWidth;
            targetWidth = maxWidth;
            targetHeight = Math.Max(1, (int)(inputBitmap.Height * scale));
        }

        var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

        using var resized = (targetWidth != inputBitmap.Width || targetHeight != inputBitmap.Height)
            ? inputBitmap.Resize(new SKImageInfo(targetWidth, targetHeight), sampling)
            : inputBitmap;

        using var sourceImage = SKImage.FromBitmap(resized);
        using var surface = SKSurface.Create(new SKImageInfo(resized.Width, resized.Height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        float[] grayscaleMatrix =
        [
            0.299f, 0.587f, 0.114f, 0, 0,
            0.299f, 0.587f, 0.114f, 0, 0,
            0.299f, 0.587f, 0.114f, 0, 0,
            0,      0,      0,      1, 0
        ];

        float translate = (-0.5f * contrast + 0.5f) * 255f;
        float[] contrastMatrix =
        [
            contrast, 0,        0,        0, translate,
            0,        contrast, 0,        0, translate,
            0,        0,        contrast, 0, translate,
            0,        0,        0,        1, 0
        ];

        using var grayFilter = SKColorFilter.CreateColorMatrix(grayscaleMatrix);
        using var contrastFilter = SKColorFilter.CreateColorMatrix(contrastMatrix);
        using var combinedFilter = SKColorFilter.CreateCompose(contrastFilter, grayFilter);

        using var paint = new SKPaint { ColorFilter = combinedFilter };
        canvas.DrawImage(sourceImage, 0, 0, sampling, paint);

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded.ToArray();
    }
}