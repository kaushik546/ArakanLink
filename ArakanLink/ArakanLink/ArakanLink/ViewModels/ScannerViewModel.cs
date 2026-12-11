using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using ArakanLink.Core.Enums;
using ArakanLink.Core.Models;
using ArakanLink.Infrastructure.Ocr;
using ArakanLink.Infrastructure.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace ArakanLink.ViewModels
{
    public class ScannerViewModel : BaseViewModel
    {
        private readonly ImagePickerService _imagePickerService;
        private readonly MauiOcrService _ocrService;
        private readonly SmartCardOcrMapper _mapper;

        private bool _isIndividualSmartCard = true;
        private string _statusMessage = "Align document inside the frame or select an image.";
        private string? _errorMessage;
        private ImageSource? _previewImageSource;

        public ScannerViewModel(
            ImagePickerService imagePickerService,
            MauiOcrService ocrService,
            SmartCardOcrMapper mapper)
        {
            _imagePickerService = imagePickerService;
            _ocrService = ocrService;
            _mapper = mapper;

            Title = "Scan Document";

            SelectIndividualCardCommand = new Command(() =>
            {
                IsIndividualSmartCard = true;
                StatusMessage = "Mode: Individual Smart Card (proGres ID, FCN, MoHA, Name).";
            });

            SelectFamilySheetCommand = new Command(() =>
            {
                IsIndividualSmartCard = false;
                StatusMessage = "Mode: Family Attestation Sheet (FCN, Case No, Camp, Roster).";
            });

            CapturePhotoCommand = new Command(async () => await CaptureAndProcessAsync());
            PickFromGalleryCommand = new Command(async () => await PickAndProcessAsync());
            EnterManuallyCommand = new Command(async () => await NavigateToReviewAsync(new OcrDraftPayload
            {
                DocumentType = IsIndividualSmartCard
                    ? DocumentType.IndividualSmartCard
                    : DocumentType.FamilyAttestationSheet
            }));
        }

        public bool IsIndividualSmartCard
        {
            get => _isIndividualSmartCard;
            set => SetProperty(ref _isIndividualSmartCard, value, onChanged: () =>
                OnPropertyChanged(nameof(IsFamilyAttestationSheet)));
        }

        public bool IsFamilyAttestationSheet
        {
            get => !_isIndividualSmartCard;
            set => IsIndividualSmartCard = !value;
        }

        public bool IsNotBusy => !IsBusy;

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value, onChanged: () =>
                OnPropertyChanged(nameof(HasError)));
        }

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public ImageSource? PreviewImageSource
        {
            get => _previewImageSource;
            private set => SetProperty(ref _previewImageSource, value);
        }

        public ICommand SelectIndividualCardCommand { get; }
        public ICommand SelectFamilySheetCommand { get; }
        public ICommand CapturePhotoCommand { get; }
        public ICommand PickFromGalleryCommand { get; }
        public ICommand EnterManuallyCommand { get; }

        private async Task CaptureAndProcessAsync()
        {
            ErrorMessage = null;
            IsBusy = true;
            StatusMessage = "Opening camera...";

            try
            {
                var bytes = await _imagePickerService.CapturePhotoBytesAsync("Capture Document");
                if (bytes is null || bytes.Length == 0)
                {
                    StatusMessage = "Camera capture cancelled.";
                    return;
                }

                await ProcessImageBytesAsync(bytes);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Camera error: {ex.Message}";
                StatusMessage = "Capture failed. Try again or enter manually.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PickAndProcessAsync()
        {
            ErrorMessage = null;
            IsBusy = true;
            StatusMessage = "Selecting image...";

            try
            {
                var bytes = await _imagePickerService.PickPhotoBytesAsync("Select Document Image");
                if (bytes is null || bytes.Length == 0)
                {
                    StatusMessage = "Image selection cancelled.";
                    return;
                }

                await ProcessImageBytesAsync(bytes);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Image load error: {ex.Message}";
                StatusMessage = "Could not load image. Try another file or enter manually.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ProcessImageBytesAsync(byte[] imageBytes)
        {
            var copy = imageBytes.ToArray();
            PreviewImageSource = ImageSource.FromStream(() => new MemoryStream(copy));

            StatusMessage = "Running on-device OCR...";
            var ocrOutput = await _ocrService.RecognizeAsync(imageBytes);

            if (!ocrOutput.Success)
            {
                ErrorMessage = "No readable text detected in the image.";
                StatusMessage = "OCR failed. You can still open the review form to enter fields manually.";
                return;
            }

            string tempFilePath = await SaveTempImageAsync(imageBytes);

            OcrDraftPayload draft = IsIndividualSmartCard
                ? _mapper.ToOcrDraftPayload(_mapper.MapToSmartCardData(ocrOutput.AllText, ocrOutput.Lines))
                : new OcrDraftPayload
                {
                    DocumentType = DocumentType.FamilyAttestationSheet,
                    RawText = ocrOutput.AllText
                };

            draft.SourceImageTempPath = tempFilePath;
            StatusMessage = "OCR complete. Opening review screen...";

            await NavigateToReviewAsync(draft);
        }

        private static async Task<string> SaveTempImageAsync(byte[] imageBytes)
        {
            string tempDir = Path.Combine(FileSystem.CacheDirectory, "ocr_temp");
            Directory.CreateDirectory(tempDir);
            string path = Path.Combine(tempDir, $"scan_{Guid.NewGuid():N}.jpg");
            await File.WriteAllBytesAsync(path, imageBytes);
            return path;
        }

        private static async Task NavigateToReviewAsync(OcrDraftPayload draft)
        {
            var parameters = new Dictionary<string, object>
            {
                ["DraftPayload"] = draft
            };

            await Shell.Current.GoToAsync("review", parameters);
        }
    }
}