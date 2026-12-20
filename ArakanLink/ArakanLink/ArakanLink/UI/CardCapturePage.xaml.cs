using ArakanLink.ViewModels;
using System.ComponentModel;

namespace ArakanLink.UI;

public partial class CardCapturePage : ContentPage
{
    private readonly CardCaptureViewModel _viewModel;
    private CancellationTokenSource? _sweepCts;

    public CardCapturePage(CardCaptureViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        StopSweepAnimation();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CardCaptureViewModel.IsBusy))
        {
            if (_viewModel.IsBusy)
            {
                _ = StartSweepAnimationAsync();
            }
            else
            {
                StopSweepAnimation();
            }
        }
    }

    private async Task StartSweepAnimationAsync()
    {
        StopSweepAnimation();
        _sweepCts = new CancellationTokenSource();
        var token = _sweepCts.Token;

        try
        {
            while (!token.IsCancellationRequested && _viewModel.IsBusy)
            {
                double travelHeight = Math.Max(PreviewContainer.Height - 6, 180);

                await ScanSweepLine.TranslateToAsync(0, travelHeight, 900, Easing.SinInOut);

                if (token.IsCancellationRequested)
                {
                    break;
                }

                await ScanSweepLine.TranslateToAsync(0, 0, 900, Easing.SinInOut);
            }
        }
        catch (TaskCanceledException)
        {
        }
        finally
        {
            ScanSweepLine.TranslationY = 0;
        }
    }

    private void StopSweepAnimation()
    {
        _sweepCts?.Cancel();
        _sweepCts?.Dispose();
        _sweepCts = null;
        ScanSweepLine.CancelAnimations();
        ScanSweepLine.TranslationY = 0;
    }
}