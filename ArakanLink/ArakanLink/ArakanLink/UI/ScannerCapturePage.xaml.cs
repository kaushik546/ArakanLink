using ArakanLink.ViewModels;

namespace ArakanLink.UI;

public partial class ScannerCapturePage : ContentPage
{
    public ScannerCapturePage(ScannerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}