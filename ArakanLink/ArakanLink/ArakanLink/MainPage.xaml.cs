using ArakanLink.ViewModels;
using Plugin.Maui.OCR;

namespace ArakanLink
{
    public partial class MainPage : ContentPage
    {
        int count = 0;

        public MainPage()
        {
            InitializeComponent();
            BindingContext = new MainPageVM();
        }

        protected async override void OnAppearing()
        {
            base.OnAppearing();

            await OcrPlugin.Default.InitAsync();
        }

        private async void OnCounterClicked(object? sender, EventArgs e)
        {
            count++;
        }        
    }
}
