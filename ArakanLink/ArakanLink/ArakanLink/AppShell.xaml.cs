using ArakanLink.Core.Constants;
using ArakanLink.UI;

namespace ArakanLink
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(AppRoutes.CardReview, typeof(CardReviewPage));
            // Routing.RegisterRoute(AppRoutes.IndividualDetail, typeof(IndividualDetailPage));
            // Routing.RegisterRoute(AppRoutes.FamilyDetail, typeof(FamilyDetailPage));
        }
    }
}
