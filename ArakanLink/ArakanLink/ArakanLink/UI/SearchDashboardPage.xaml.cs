using ArakanLink.ViewModels;

namespace ArakanLink.UI;

public partial class SearchDashboardPage : ContentPage
{
    public SearchDashboardViewModel ViewModel { get; }

    public SearchDashboardPage(SearchDashboardViewModel viewModel)
    {
        InitializeComponent();
        ViewModel = viewModel;
        BindingContext = ViewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.LoadRecentRecordsAsync();
    }
}