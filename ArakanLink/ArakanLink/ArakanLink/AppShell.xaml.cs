using ArakanLink.UI;

namespace ArakanLink
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute("review", typeof(OcrReviewPage));
        }
    }
}
