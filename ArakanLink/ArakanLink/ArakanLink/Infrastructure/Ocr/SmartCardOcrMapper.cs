using ArakanLink.Core.Enums;
using ArakanLink.Core.Models;

namespace ArakanLink.Infrastructure.Ocr;

public class SmartCardOcrMapper
{
    private readonly DocumentRegexParser _regexParser;

    public SmartCardOcrMapper(DocumentRegexParser regexParser)
    {
        _regexParser = regexParser;
    }

    public SmartCardMappedData MapToSmartCardData(string allText, IReadOnlyList<string> lines)
    {
        var draft = _regexParser.ParseIndividualSmartCard(allText, lines);

        return new SmartCardMappedData
        {
            FamilyProGresNo = draft.FamilyProGresNo,
            IndividualProGresNo = draft.IndividualProGresNo,
            FcnNo = draft.FCNNo,
            MohaNo = draft.MoHANo,
            FullName = draft.FullName,
            DateOfBirth = draft.DateOfBirthText,
            Sex = draft.Sex,
            OriginCountry = draft.OriginCountry,
            IssuedDate = draft.IssuedDateText,
            FathersName = draft.FathersName,
            MothersName = draft.MothersName,
            RawText = draft.RawText
        };
    }

    public OcrDraftPayload MapDocumentToDraft(DocumentType documentType, string allText, IReadOnlyList<string> lines)
    {
        return _regexParser.Parse(documentType, allText, lines);
    }

    public OcrDraftPayload ToOcrDraftPayload(SmartCardMappedData mapped)
    {
        var draft = new OcrDraftPayload
        {
            DocumentType = DocumentType.IndividualSmartCard,
            RawText = mapped.RawText,
            FCNNo = mapped.FcnNo,
            FamilyProGresNo = mapped.FamilyProGresNo,
            IndividualProGresNo = mapped.IndividualProGresNo,
            MoHANo = mapped.MohaNo,
            FullName = mapped.FullName,
            DateOfBirthText = mapped.DateOfBirth,
            Sex = mapped.Sex,
            FathersName = mapped.FathersName,
            MothersName = mapped.MothersName,
            OriginCountry = mapped.OriginCountry,
            IssuedDateText = mapped.IssuedDate
        };

        if (string.IsNullOrWhiteSpace(draft.FCNNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FCNNo));
        }            

        if (string.IsNullOrWhiteSpace(draft.FullName))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FullName));
        }

        if (string.IsNullOrWhiteSpace(draft.MoHANo) || draft.MoHANo.Length != 17)
        {
            draft.LowConfidenceFields.Add(nameof(draft.MoHANo));
        }

        if (string.IsNullOrWhiteSpace(draft.IndividualProGresNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.IndividualProGresNo));
        }

        if (string.IsNullOrWhiteSpace(draft.MothersName))
        {
            draft.LowConfidenceFields.Add(nameof(draft.MothersName));
        }

        return draft;
    }
}