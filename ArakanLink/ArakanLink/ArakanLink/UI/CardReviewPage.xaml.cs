using ArakanLink.ViewModels;

namespace ArakanLink.UI;

public partial class CardReviewPage : ContentPage
{
    public CardReviewPage(CardReviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}