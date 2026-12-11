using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Infrastructure.Services
{
    public class ImagePickerService
    {
        public async Task<byte[]?> CapturePhotoBytesAsync(string title = "Capture ID Card")
        {
            if (!MediaPicker.Default.IsCaptureSupported)
                return null;

            var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
            {
                Title = title
            });

            return await ReadFileResultToBytesAsync(photo);
        }

        public async Task<byte[]?> PickPhotoBytesAsync(string title = "Select an ID Card Image")
        {
            var results = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
            {
                SelectionLimit = 1,
                Title = title
            });

            var file = results?.FirstOrDefault();
            return await ReadFileResultToBytesAsync(file);
        }

        private static async Task<byte[]?> ReadFileResultToBytesAsync(FileResult? file)
        {
            if (file is null)
                return null;

            await using var stream = await file.OpenReadAsync();
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
    }
}
