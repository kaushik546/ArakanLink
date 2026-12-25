using ArakanLink.Core.Enums;
using ArakanLink.Core.Interfaces;
using ArakanLink.Core.Models;
using ArakanLink.Infrastructure.Ocr;
using ArakanLink.Infrastructure.Services;
using System.Windows.Input;

namespace ArakanLink.ViewModels;

public class CardCaptureViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly ImagePickerService _imagePickerService;
    private readonly MauiOcrService _ocrService;
    private readonly SmartCardOcrMapper _mapper;
    private readonly IRecordRepository? _recordRepository;

    private bool _isIndividualSmartCard = true;
    private string _statusMessage = "Ready to capture Individual Smart Card.";
    private ImageSource? _previewImageSource;

    public ICommand SelectIndividualCardCommand { get; }
    public ICommand SelectFamilySheetCommand { get; }
    public ICommand CapturePhotoCommand { get; }
    public ICommand PickFromGalleryCommand { get; }
    public ICommand EnterManuallyCommand { get; }

    public CardCaptureViewModel(INavigationService navigationService, ImagePickerService imagePickerService, MauiOcrService ocrService,
                                SmartCardOcrMapper mapper, IRecordRepository? recordRepository = null)
    {
        _navigationService = navigationService;
        _imagePickerService = imagePickerService;
        _ocrService = ocrService;
        _mapper = mapper;
        _recordRepository = recordRepository;

        Title = "Capture";

        SelectIndividualCardCommand = new Command(() =>
        {
            IsIndividualSmartCard = true;
            StatusMessage = "Ready to capture Individual Smart Card.";
        });

        SelectFamilySheetCommand = new Command(() =>
        {
            IsIndividualSmartCard = false;
            StatusMessage = "Ready to capture Family Attestation Sheet.";
        });

        CapturePhotoCommand = new Command(async () => await CaptureAndProcessAsync());
        PickFromGalleryCommand = new Command(async () => await PickAndProcessAsync());
        EnterManuallyCommand = new Command(async () => await OpenManualEntryAsync());
    }

    public bool IsIndividualSmartCard
    {
        get => _isIndividualSmartCard;
        set
        {
            if (SetProperty(ref _isIndividualSmartCard, value))
            {
                OnPropertyChanged(nameof(IsFamilyAttestationSheet));
                OnPropertyChanged(nameof(ModeTitle));
                OnPropertyChanged(nameof(IndividualTabBackground));
                OnPropertyChanged(nameof(IndividualTabTextColor));
                OnPropertyChanged(nameof(FamilyTabBackground));
                OnPropertyChanged(nameof(FamilyTabTextColor));
            }
        }
    }

    public bool IsFamilyAttestationSheet
    {
        get => !_isIndividualSmartCard;
        set => IsIndividualSmartCard = !value;
    }

    public string ModeTitle => IsIndividualSmartCard ? "Individual UNHCR Smart Card" : "Family Attestation Sheet";

    public Color IndividualTabBackground => IsIndividualSmartCard ? Color.FromArgb("#0F766E") : Colors.Transparent;
    public Color IndividualTabTextColor => IsIndividualSmartCard ? Colors.White : Color.FromArgb("#475569");

    public Color FamilyTabBackground => IsFamilyAttestationSheet ? Color.FromArgb("#0F766E") : Colors.Transparent;
    public Color FamilyTabTextColor => IsFamilyAttestationSheet ? Colors.White : Color.FromArgb("#475569");

    public bool IsNotBusy => !IsBusy;

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public ImageSource? PreviewImageSource
    {
        get => _previewImageSource;
        private set
        {
            if (SetProperty(ref _previewImageSource, value))
            {
                OnPropertyChanged(nameof(HasPreview));
                OnPropertyChanged(nameof(HasNoPreview));
            }
        }
    }

    public bool HasPreview => PreviewImageSource is not null;
    public bool HasNoPreview => PreviewImageSource is null;

    private void SetBusyState(bool busy)
    {
        IsBusy = busy;
        OnPropertyChanged(nameof(IsNotBusy));
    }

    private async Task CaptureAndProcessAsync()
    {
        SetBusyState(true);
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
            SetBusyState(false);
            StatusMessage = "Camera capture failed.";
            await ShowOcrFailedPopupAsync($"Camera error: {ex.Message}");
        }
        finally
        {
            SetBusyState(false);
        }
    }

    private async Task PickAndProcessAsync()
    {
        SetBusyState(true);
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
            SetBusyState(false);
            StatusMessage = "Could not load image.";
            await ShowOcrFailedPopupAsync($"Image load error: {ex.Message}");
        }
        finally
        {
            SetBusyState(false);
        }
    }

    private async Task ProcessImageBytesAsync(byte[] imageBytes)
    {
        var copy = imageBytes.ToArray();
        PreviewImageSource = ImageSource.FromStream(() => new MemoryStream(copy));

        StatusMessage = "Reading document text...";
        var ocrOutput = await _ocrService.RecognizeAsync(imageBytes);

        if (!ocrOutput.Success)
        {
            SetBusyState(false);
            StatusMessage = "No readable text detected.";
            await ShowOcrFailedPopupAsync("No readable text was detected in this image. Retake a clearer photo or enter the fields manually.");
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

        StatusMessage = "Checking for duplicate records...";
        var duplicate = await CheckDuplicateAsync(draft);

        SetBusyState(false);

        if (duplicate is not null)
        {
            await HandleDuplicateDetectedAsync(draft, duplicate);
            return;
        }

        StatusMessage = "Opening review...";
        await NavigateToReviewAsync(draft);
    }

    private async Task<DuplicateMatchResult?> CheckDuplicateAsync(OcrDraftPayload draft)
    {
        // TODO: Wire to _recordRepository lookup by IndividualProGresNo and MoHANo once SQLCipher repository is implemented
        if (_recordRepository is null)
        {
            return null;
        }

        await Task.CompletedTask;
        return null;
    }

    private async Task HandleDuplicateDetectedAsync(OcrDraftPayload draft, DuplicateMatchResult duplicate)
    {
        var page = Shell.Current.CurrentPage;

        if (page is null)
        {
            return;
        }

        string title = $"Duplicate {duplicate.MatchedField} Detected ({duplicate.MatchedValue})";
        string? choice = await page.DisplayActionSheetAsync(title, "Retake Photo", null, "Edit / Review Fields", "View Existing Record");

        if (choice == "Edit / Review Fields")
        {
            await NavigateToReviewAsync(draft);
        }
        else if (choice == "View Existing Record")
        {
            try
            {
                await _navigationService.GoToIndividualDetailAsync(duplicate.ExistingRecordId);
            }
            catch (Exception ex)
            {
                StatusMessage = "Could not open existing record.";
                await ShowNavigationErrorAsync(ex.Message);
            }
        }
        else
        {
            PreviewImageSource = null;
            StatusMessage = "Ready to capture a new photo.";
        }
    }

    private async Task ShowOcrFailedPopupAsync(string message)
    {
        var page = Shell.Current.CurrentPage;

        if (page is null)
        {
            return;
        }

        bool enterManually = await page.DisplayAlertAsync("OCR Failed", message, "Enter Manually", "Retake");

        if (enterManually)
        {
            await OpenManualEntryAsync();
        }
        else
        {
            PreviewImageSource = null;
            StatusMessage = IsIndividualSmartCard ? "Ready to capture Individual Smart Card." : "Ready to capture Family Attestation Sheet.";
        }
    }

    private async Task OpenManualEntryAsync()
    {
        var draft = new OcrDraftPayload
        {
            DocumentType = IsIndividualSmartCard ? DocumentType.IndividualSmartCard : DocumentType.FamilyAttestationSheet
        };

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

    private async Task NavigateToReviewAsync(OcrDraftPayload draft)
    {
        NavigationResult result = await _navigationService.GoToCardReviewAsync(draft);

        if (!result.Succeeded)
        {
            StatusMessage = "Could not open review screen.";
            var page = Shell.Current?.CurrentPage;

            if (page is not null)
            {
                await page.DisplayAlertAsync("Navigation Error", result.ErrorMessage ?? "Unable to open review screen.", "OK");
            }
        }
    }

    private static async Task ShowNavigationErrorAsync(string errorDetail)
    {
        var page = Shell.Current?.CurrentPage;

        if (page is null)
        {
            return;
        }

        await page.DisplayAlertAsync("Navigation Error", $"Unable to open the next screen: {errorDetail}", "OK");
    }

    private sealed record DuplicateMatchResult(Guid ExistingRecordId, string MatchedField, string MatchedValue);
}