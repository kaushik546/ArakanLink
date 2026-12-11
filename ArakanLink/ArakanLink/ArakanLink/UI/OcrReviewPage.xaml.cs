using ArakanLink.ViewModels;

namespace ArakanLink.UI;

public partial class OcrReviewPage : ContentPage
{
    public OcrReviewPage(OcrReviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}