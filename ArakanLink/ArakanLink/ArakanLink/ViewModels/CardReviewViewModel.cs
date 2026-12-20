using ArakanLink.Core.Constants;
using ArakanLink.Core.Interfaces;
using ArakanLink.Core.Models;
using System.Windows.Input;

namespace ArakanLink.ViewModels;

[QueryProperty(nameof(DraftPayload), AppRoutes.DraftPayloadParam)]
public class CardReviewViewModel : BaseViewModel
{
    private readonly INavigationService _navigationService;
    private readonly IRecordRepository? _recordRepository;
    private readonly HashSet<string> _lowConfidenceFields = new(StringComparer.OrdinalIgnoreCase);

    private OcrDraftPayload? _draftPayload;
    private string _fullName = string.Empty;
    private string _fcnNo = string.Empty;
    private string _individualProGresNo = string.Empty;
    private string _familyProGresNo = string.Empty;
    private string _moHaNo = string.Empty;
    private string _dateOfBirthText = string.Empty;
    private string _sex = string.Empty;
    private string _fathersName = string.Empty;
    private string _mothersName = string.Empty;
    private bool _isMarkedVerified;

    public ICommand SaveCommand { get; }
    public ICommand DiscardCommand { get; }
    public ICommand ToggleVerifiedCommand { get; }

    public CardReviewViewModel(INavigationService navigationService, IRecordRepository? recordRepository = null)
    {
        _navigationService = navigationService;
        _recordRepository = recordRepository;
        Title = "Review";

        SaveCommand = new Command(async () => await SaveAsync(), () => CanSave);
        DiscardCommand = new Command(async () => await DiscardAsync(), () => IsNotBusy);
        ToggleVerifiedCommand = new Command(() =>
        {
            IsMarkedVerified = !IsMarkedVerified;
        });
    }

    public OcrDraftPayload? DraftPayload
    {
        get => _draftPayload;
        set
        {
            if (SetProperty(ref _draftPayload, value))
            {
                LoadFromDraft();
            }
        }
    }

    public bool IsNotBusy => !IsBusy;

    public string FullName
    {
        get => _fullName;
        set
        {
            if (SetProperty(ref _fullName, value))
            {
                _lowConfidenceFields.Remove(nameof(OcrDraftPayload.FullName));
                NotifyFullNameState();
                RefreshSaveState();
            }
        }
    }

    public string FcnNo
    {
        get => _fcnNo;
        set
        {
            if (SetProperty(ref _fcnNo, value))
            {
                _lowConfidenceFields.Remove(nameof(OcrDraftPayload.FCNNo));
                NotifyFcnState();
                RefreshSaveState();
            }
        }
    }

    public string IndividualProGresNo
    {
        get => _individualProGresNo;
        set
        {
            if (SetProperty(ref _individualProGresNo, value))
            {
                _lowConfidenceFields.Remove(nameof(OcrDraftPayload.IndividualProGresNo));
                NotifyIndividualProGresState();
                RefreshSaveState();
            }
        }
    }

    public string FamilyProGresNo
    {
        get => _familyProGresNo;
        set => SetProperty(ref _familyProGresNo, value);
    }

    public string MoHaNo
    {
        get => _moHaNo;
        set
        {
            if (SetProperty(ref _moHaNo, value))
            {
                _lowConfidenceFields.Remove(nameof(OcrDraftPayload.MoHANo));
                NotifyMoHaState();
                RefreshSaveState();
            }
        }
    }

    public string DateOfBirthText
    {
        get => _dateOfBirthText;
        set
        {
            if (SetProperty(ref _dateOfBirthText, value))
            {
                NotifyDobState();
                RefreshSaveState();
            }
        }
    }

    public string Sex
    {
        get => _sex;
        set
        {
            if (SetProperty(ref _sex, value))
            {
                NotifySexState();
                RefreshSaveState();
            }
        }
    }

    public string FathersName
    {
        get => _fathersName;
        set => SetProperty(ref _fathersName, value);
    }

    public string MothersName
    {
        get => _mothersName;
        set
        {
            if (SetProperty(ref _mothersName, value))
            {
                _lowConfidenceFields.Remove(nameof(OcrDraftPayload.MothersName));
                NotifyMothersNameState();
            }
        }
    }

    public bool IsMarkedVerified
    {
        get => _isMarkedVerified;
        set
        {
            if (SetProperty(ref _isMarkedVerified, value))
            {
                OnPropertyChanged(nameof(SaveButtonText));
            }
        }
    }

    // Validation & Low-Confidence States
    public string FullNameError => string.IsNullOrWhiteSpace(FullName) ? "Full Name is required." : string.Empty;
    public bool HasFullNameError => !string.IsNullOrEmpty(FullNameError);
    public bool ShowFullNameWarning => !HasFullNameError && _lowConfidenceFields.Contains(nameof(OcrDraftPayload.FullName));
    public Color FullNameBorderColor => GetFieldBorderColor(HasFullNameError, ShowFullNameWarning);
    public Color FullNameBackground => GetFieldBackgroundColor(HasFullNameError, ShowFullNameWarning);

    public string FcnError => string.IsNullOrWhiteSpace(FcnNo) ? "FCN No is required." : string.Empty;
    public bool HasFcnError => !string.IsNullOrEmpty(FcnError);
    public bool ShowFcnWarning => !HasFcnError && _lowConfidenceFields.Contains(nameof(OcrDraftPayload.FCNNo));
    public Color FcnBorderColor => GetFieldBorderColor(HasFcnError, ShowFcnWarning);
    public Color FcnBackground => GetFieldBackgroundColor(HasFcnError, ShowFcnWarning);

    public string IndividualProGresError => string.IsNullOrWhiteSpace(IndividualProGresNo) ? "Individual proGres No is required." : string.Empty;
    public bool HasIndividualProGresError => !string.IsNullOrEmpty(IndividualProGresError);
    public bool ShowIndividualProGresWarning => !HasIndividualProGresError && _lowConfidenceFields.Contains(nameof(OcrDraftPayload.IndividualProGresNo));
    public Color IndividualProGresBorderColor => GetFieldBorderColor(HasIndividualProGresError, ShowIndividualProGresWarning);
    public Color IndividualProGresBackground => GetFieldBackgroundColor(HasIndividualProGresError, ShowIndividualProGresWarning);

    public string MoHaError => GetMoHaError();
    public bool HasMoHaError => !string.IsNullOrEmpty(MoHaError);
    public bool ShowMoHaWarning => !HasMoHaError && _lowConfidenceFields.Contains(nameof(OcrDraftPayload.MoHANo));
    public string MoHaDigitCountText => $"{MoHaNo.Trim().Length} / 17 digits";
    public Color MoHaCountColor => MoHaNo.Trim().Length == 17 && MoHaNo.Trim().All(char.IsDigit) ? Color.FromArgb("#0F766E") : Color.FromArgb("#DC2626");
    public Color MoHaBorderColor => GetFieldBorderColor(HasMoHaError, ShowMoHaWarning);
    public Color MoHaBackground => GetFieldBackgroundColor(HasMoHaError, ShowMoHaWarning);

    public string DobError => string.IsNullOrWhiteSpace(DateOfBirthText) ? "Date of Birth is required." : string.Empty;
    public bool HasDobError => !string.IsNullOrEmpty(DobError);
    public Color DobBorderColor => GetFieldBorderColor(HasDobError, false);
    public Color DobBackground => GetFieldBackgroundColor(HasDobError, false);

    public string SexError => string.IsNullOrWhiteSpace(Sex) ? "Sex is required." : string.Empty;
    public bool HasSexError => !string.IsNullOrEmpty(SexError);
    public Color SexBorderColor => GetFieldBorderColor(HasSexError, false);
    public Color SexBackground => GetFieldBackgroundColor(HasSexError, false);

    public bool ShowMothersNameWarning => _lowConfidenceFields.Contains(nameof(OcrDraftPayload.MothersName));
    public Color MothersNameBorderColor => GetFieldBorderColor(false, ShowMothersNameWarning);
    public Color MothersNameBackground => GetFieldBackgroundColor(false, ShowMothersNameWarning);

    public bool CanSave => IsNotBusy && !HasFullNameError && !HasFcnError && !HasIndividualProGresError && !HasMoHaError && !HasDobError && !HasSexError;
    public string SaveButtonText => IsMarkedVerified ? "Verify & Save" : "Save";
    public Color SaveButtonBackground => CanSave ? Color.FromArgb("#0F766E") : Color.FromArgb("#94A3B8");

    private string GetMoHaError()
    {
        string trimmed = MoHaNo.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return "17-digit MoHA No is required.";
        }

        if (!trimmed.All(char.IsDigit))
        {
            return "MoHA No must contain digits only (check 0 vs O).";
        }

        if (trimmed.Length != 17)
        {
            return $"MoHA No must be exactly 17 digits ({trimmed.Length}/17).";
        }

        return string.Empty;
    }

    private static Color GetFieldBorderColor(bool hasError, bool hasWarning)
    {
        if (hasError)
        {
            return Color.FromArgb("#DC2626");
        }

        if (hasWarning)
        {
            return Color.FromArgb("#D97706");
        }

        return Color.FromArgb("#CBD5E1");
    }

    private static Color GetFieldBackgroundColor(bool hasError, bool hasWarning)
    {
        if (hasError)
        {
            return Color.FromArgb("#FEF2F2");
        }

        if (hasWarning)
        {
            return Color.FromArgb("#FEF3C7");
        }

        return Colors.White;
    }

    private void LoadFromDraft()
    {
        _lowConfidenceFields.Clear();

        if (DraftPayload is not null)
        {
            if (DraftPayload.LowConfidenceFields is not null)
            {
                foreach (var field in DraftPayload.LowConfidenceFields)
                {
                    _lowConfidenceFields.Add(field);
                }
            }

            _fullName = DraftPayload.FullName ?? string.Empty;
            _fcnNo = DraftPayload.FCNNo ?? string.Empty;
            _individualProGresNo = DraftPayload.IndividualProGresNo ?? string.Empty;
            _familyProGresNo = DraftPayload.FamilyProGresNo ?? string.Empty;
            _moHaNo = DraftPayload.MoHANo ?? string.Empty;
            _dateOfBirthText = DraftPayload.DateOfBirthText ?? string.Empty;
            _sex = DraftPayload.Sex ?? string.Empty;
            _fathersName = DraftPayload.FathersName ?? string.Empty;
            _mothersName = DraftPayload.MothersName ?? string.Empty;
        }

        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(FcnNo));
        OnPropertyChanged(nameof(IndividualProGresNo));
        OnPropertyChanged(nameof(FamilyProGresNo));
        OnPropertyChanged(nameof(MoHaNo));
        OnPropertyChanged(nameof(DateOfBirthText));
        OnPropertyChanged(nameof(Sex));
        OnPropertyChanged(nameof(FathersName));
        OnPropertyChanged(nameof(MothersName));

        NotifyFullNameState();
        NotifyFcnState();
        NotifyIndividualProGresState();
        NotifyMoHaState();
        NotifyDobState();
        NotifySexState();
        NotifyMothersNameState();
        RefreshSaveState();
    }

    private void SetBusyState(bool busy)
    {
        IsBusy = busy;
        OnPropertyChanged(nameof(IsNotBusy));
        RefreshSaveState();
        ((Command)DiscardCommand).ChangeCanExecute();
    }

    private void RefreshSaveState()
    {
        OnPropertyChanged(nameof(CanSave));
        OnPropertyChanged(nameof(SaveButtonBackground));
        ((Command)SaveCommand).ChangeCanExecute();
    }

    private void NotifyFullNameState()
    {
        OnPropertyChanged(nameof(FullNameError));
        OnPropertyChanged(nameof(HasFullNameError));
        OnPropertyChanged(nameof(ShowFullNameWarning));
        OnPropertyChanged(nameof(FullNameBorderColor));
        OnPropertyChanged(nameof(FullNameBackground));
    }

    private void NotifyFcnState()
    {
        OnPropertyChanged(nameof(FcnError));
        OnPropertyChanged(nameof(HasFcnError));
        OnPropertyChanged(nameof(ShowFcnWarning));
        OnPropertyChanged(nameof(FcnBorderColor));
        OnPropertyChanged(nameof(FcnBackground));
    }

    private void NotifyIndividualProGresState()
    {
        OnPropertyChanged(nameof(IndividualProGresError));
        OnPropertyChanged(nameof(HasIndividualProGresError));
        OnPropertyChanged(nameof(ShowIndividualProGresWarning));
        OnPropertyChanged(nameof(IndividualProGresBorderColor));
        OnPropertyChanged(nameof(IndividualProGresBackground));
    }

    private void NotifyMoHaState()
    {
        OnPropertyChanged(nameof(MoHaError));
        OnPropertyChanged(nameof(HasMoHaError));
        OnPropertyChanged(nameof(ShowMoHaWarning));
        OnPropertyChanged(nameof(MoHaDigitCountText));
        OnPropertyChanged(nameof(MoHaCountColor));
        OnPropertyChanged(nameof(MoHaBorderColor));
        OnPropertyChanged(nameof(MoHaBackground));
    }

    private void NotifyDobState()
    {
        OnPropertyChanged(nameof(DobError));
        OnPropertyChanged(nameof(HasDobError));
        OnPropertyChanged(nameof(DobBorderColor));
        OnPropertyChanged(nameof(DobBackground));
    }

    private void NotifySexState()
    {
        OnPropertyChanged(nameof(SexError));
        OnPropertyChanged(nameof(HasSexError));
        OnPropertyChanged(nameof(SexBorderColor));
        OnPropertyChanged(nameof(SexBackground));
    }

    private void NotifyMothersNameState()
    {
        OnPropertyChanged(nameof(ShowMothersNameWarning));
        OnPropertyChanged(nameof(MothersNameBorderColor));
        OnPropertyChanged(nameof(MothersNameBackground));
    }

    private async Task SaveAsync()
    {
        if (!CanSave)
        {
            return;
        }

        SetBusyState(true);

        try
        {
            SyncFieldsToDraft();

            var duplicate = await CheckDuplicateOnSaveAsync();

            if (duplicate is not null)
            {
                SetBusyState(false);
                await HandleSaveDuplicateAsync(duplicate);
                return;
            }

            // TODO: Map DraftPayload to IndividualRecord / FamilyAttestation and persist via _recordRepository
            CleanupTempImage();
            await _navigationService.GoBackAsync();
        }
        finally
        {
            SetBusyState(false);
        }
    }

    private void SyncFieldsToDraft()
    {
        DraftPayload ??= new OcrDraftPayload();

        DraftPayload.FullName = FullName.Trim();
        DraftPayload.FCNNo = FcnNo.Trim();
        DraftPayload.IndividualProGresNo = IndividualProGresNo.Trim();
        DraftPayload.FamilyProGresNo = FamilyProGresNo.Trim();
        DraftPayload.MoHANo = MoHaNo.Trim();
        DraftPayload.DateOfBirthText = DateOfBirthText.Trim();
        DraftPayload.Sex = Sex.Trim();
        DraftPayload.FathersName = FathersName.Trim();
        DraftPayload.MothersName = MothersName.Trim();
    }

    private async Task<DuplicateMatchResult?> CheckDuplicateOnSaveAsync()
    {
        // TODO: Re-check IndividualProGresNo and MoHANo against _recordRepository once SQLCipher repository is wired
        if (_recordRepository is null)
        {
            return null;
        }

        await Task.CompletedTask;
        return null;
    }

    private async Task HandleSaveDuplicateAsync(DuplicateMatchResult duplicate)
    {
        var page = Shell.Current.CurrentPage;

        if (page is null)
        {
            return;
        }

        string title = $"Duplicate {duplicate.MatchedField} Detected ({duplicate.MatchedValue})";
        string? choice = await page.DisplayActionSheetAsync(title, "Retake Photo", null, "Send for Review", "View Existing Record");

        if (choice == "Send for Review")
        {
            // TODO: Persist record flagged as NeedsReview / PendingDuplicateReview via _recordRepository
            CleanupTempImage();
            await _navigationService.GoBackAsync();
        }
        else if (choice == "View Existing Record")
        {
            await _navigationService.GoToIndividualDetailAsync(duplicate.ExistingRecordId);
        }
        else
        {
            await DiscardAsync();
        }
    }

    private async Task DiscardAsync()
    {
        CleanupTempImage();
        await _navigationService.GoBackAsync();
    }

    private void CleanupTempImage()
    {
        if (!string.IsNullOrWhiteSpace(DraftPayload?.SourceImageTempPath) && File.Exists(DraftPayload.SourceImageTempPath))
        {
            try
            {
                File.Delete(DraftPayload.SourceImageTempPath);
            }
            catch
            {
            }
        }
    }

    private sealed record DuplicateMatchResult(Guid ExistingRecordId, string MatchedField, string MatchedValue);
}