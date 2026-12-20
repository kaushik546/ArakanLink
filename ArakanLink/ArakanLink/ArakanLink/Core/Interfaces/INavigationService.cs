using ArakanLink.Core.Models;

namespace ArakanLink.Core.Interfaces;

public interface INavigationService
{
    Task GoToRecordsTabAsync();
    Task GoToCaptureTabAsync();
    Task GoToDataCenterTabAsync();
    Task GoToCardReviewAsync(OcrDraftPayload draft);
    Task GoToIndividualDetailAsync(Guid recordId);
    Task GoToFamilyDetailAsync(Guid familyId);
    Task GoBackAsync();
}