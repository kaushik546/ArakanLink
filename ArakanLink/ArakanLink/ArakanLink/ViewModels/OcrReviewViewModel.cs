using ArakanLink.Core.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Input;

namespace ArakanLink.ViewModels
{
    [QueryProperty(nameof(DraftPayload), "DraftPayload")]
    public class OcrReviewViewModel : BaseViewModel
    {
        private OcrDraftPayload? _draftPayload;
        private ImageSource? _sourceImagePreview;

        public OcrReviewViewModel()
        {
            Title = "Review OCR Data";
            SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
            DiscardCommand = new Command(async () => await DiscardAsync(), () => !IsBusy);
        }

        public OcrDraftPayload? DraftPayload
        {
            get => _draftPayload;
            set
            {
                SetProperty(ref _draftPayload, value, onChanged: OnDraftPayloadChanged);
            }
        }

        public ImageSource? SourceImagePreview
        {
            get => _sourceImagePreview;
            private set => SetProperty(ref _sourceImagePreview, value);
        }

        public ICommand SaveCommand { get; }
        public ICommand DiscardCommand { get; }

        private void OnDraftPayloadChanged()
        {
            if (!string.IsNullOrWhiteSpace(DraftPayload?.SourceImageTempPath) &&
                File.Exists(DraftPayload.SourceImageTempPath))
            {
                SourceImagePreview = ImageSource.FromFile(DraftPayload.SourceImageTempPath);
            }
            else
            {
                SourceImagePreview = null;
            }

            OnPropertyChanged(nameof(HasLowConfidenceWarnings));
        }

        public bool HasLowConfidenceWarnings =>
            DraftPayload?.LowConfidenceFields is { Count: > 0 };

        private async Task SaveAsync()
        {
            if (DraftPayload is null)
                return;

            IsBusy = true;
            try
            {
                // TODO: Validate required fields, check duplicates, map to IndividualRecord / FamilyAttestation,
                // and persist via IRecordRepository before navigating back.
                await Shell.Current.GoToAsync("..");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task DiscardAsync()
        {
            // Optionally clean up temp scan file if desired
            if (!string.IsNullOrWhiteSpace(DraftPayload?.SourceImageTempPath) &&
                File.Exists(DraftPayload.SourceImageTempPath))
            {
                try { File.Delete(DraftPayload.SourceImageTempPath); } catch { /* ignore */ }
            }

            await Shell.Current.GoToAsync("..");
        }
    }
}
