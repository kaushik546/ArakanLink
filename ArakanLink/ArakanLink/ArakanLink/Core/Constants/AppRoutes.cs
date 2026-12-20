namespace ArakanLink.Core.Constants;

public static class AppRoutes
{
    // Bottom Tab Routes (match Route="..." in AppShell.xaml)
    public const string RecordsTab = "//search";
    public const string CaptureTab = "//scan";
    public const string DataCenterTab = "//data";

    // Sub-Page Routes (flat names — no "/" so Shell never misparses them)
    public const string CardReview = "card-review";
    public const string IndividualDetail = "individual-detail";
    public const string FamilyDetail = "family-detail";

    // Query Parameter Keys
    public const string DraftPayloadParam = "DraftPayload";
    public const string RecordIdParam = "id";
}