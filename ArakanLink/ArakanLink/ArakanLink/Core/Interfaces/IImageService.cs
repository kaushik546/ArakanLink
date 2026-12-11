using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Interfaces
{
    public interface IImageService
    {
        Task<byte[]?> CapturePhotoBytesAsync(string title = "Capture Document", CancellationToken cancellationToken = default);
        Task<byte[]?> PickPhotoBytesAsync(string title = "Select Document Image", CancellationToken cancellationToken = default);

        Task<string> SaveCroppedPortraitAsync(
            byte[] sourceImageBytes,
            float normalizedX,
            float normalizedY,
            float normalizedWidth,
            float normalizedHeight,
            string outputFileBaseName,
            int maxDimension = 400,
            int quality = 75,
            CancellationToken cancellationToken = default);

        Task<string> SaveDocumentScanAsync(
            byte[] imageBytes,
            string outputFileBaseName,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteMediaFileAsync(string? relativeOrFullPath, CancellationToken cancellationToken = default);
    }
}
