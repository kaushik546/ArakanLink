using System.Globalization;
using System.Text.RegularExpressions;
using ArakanLink.Core.Constants;
using ArakanLink.Core.Enums;
using ArakanLink.Core.Models;

namespace ArakanLink.Infrastructure.Ocr;

public class DocumentRegexParser
{
    private static readonly string[] SupportedDateFormats =
    [
        "dd-MMM-yyyy",
        "dd MMM yyyy",
        "d-MMM-yyyy",
        "d MMM yyyy"
    ];

    private static readonly HashSet<string> ValidRelationshipCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "FP", "WIF", "HUS", "SON", "DAU", "GCM", "GCF", "NEP", "NIE", "BRO", "SIS", "MOT", "FAT", "OTH"
    };

    private static readonly HashSet<string> NoiseTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "NAME", "FATHER", "FATHERS", "FATHER'S", "MOTHER", "MOTHERS", "MOTHER'S",
        "SEX", "MALE", "FEMALE", "DATE", "BIRTH", "ISSUED", "ORIGIN", "COUNTRY",
        "MYANMAR", "UNHCR", "FCN", "PROGRES", "MOHA", "NO", "STRI"
    };

    public OcrDraftPayload Parse(DocumentType documentType, string allText, IReadOnlyList<string> lines)
    {
        return documentType == DocumentType.IndividualSmartCard
            ? ParseIndividualSmartCard(allText, lines)
            : ParseFamilyAttestationSheet(allText, lines);
    }

    public OcrDraftPayload ParseIndividualSmartCard(string allText, IReadOnlyList<string> lines)
    {
        var draft = new OcrDraftPayload
        {
            DocumentType = DocumentType.IndividualSmartCard,
            RawText = allText,
            FamilyProGresNo = ExtractFamilyProGresNo(allText),
            IndividualProGresNo = ExtractIndividualProGresNo(allText),
            FCNNo = ExtractFcnNo(allText),
            MoHANo = ExtractMohaNo(allText),
            Sex = ExtractSex(allText),
            OriginCountry = ExtractOriginCountry(allText)
        };

        var dates = ExtractNormalizedDates(allText);
        if (dates.Count >= 1)
            draft.DateOfBirthText = dates[0];
        if (dates.Count >= 2)
            draft.IssuedDateText = dates[1];

        ExtractSmartCardNames(lines, draft);
        ApplySmartCardValidationFlags(draft);

        return draft;
    }

    public OcrDraftPayload ParseFamilyAttestationSheet(string allText, IReadOnlyList<string> lines)
    {
        var draft = new OcrDraftPayload
        {
            DocumentType = DocumentType.FamilyAttestationSheet,
            RawText = allText,
            FCNNo = ExtractFcnNo(allText),
            CaseNo = ExtractFamilyProGresNo(allText),
            PaperSerialNo = ExtractPaperSerialNo(allText),
            CampAddress = ExtractCampAddress(allText, lines),
            FamilySize = ExtractFamilySize(allText)
        };

        foreach (var line in lines)
        {
            var member = TryParseFamilyMemberRow(line, draft.FCNNo, draft.CaseNo);
            if (member is not null)
                draft.ParsedMembers.Add(member);
        }

        if (string.IsNullOrWhiteSpace(draft.FCNNo))
            draft.LowConfidenceFields.Add(nameof(draft.FCNNo));

        if (string.IsNullOrWhiteSpace(draft.CaseNo))
            draft.LowConfidenceFields.Add(nameof(draft.CaseNo));

        if (string.IsNullOrWhiteSpace(draft.CampAddress))
            draft.LowConfidenceFields.Add(nameof(draft.CampAddress));

        if (!draft.FamilySize.HasValue || draft.FamilySize.Value <= 0)
            draft.LowConfidenceFields.Add(nameof(draft.FamilySize));

        return draft;
    }

    public string? ExtractFamilyProGresNo(string text)
    {
        var match = Regex.Match(text, AppConstants.FamilyProGresRegex, RegexOptions.IgnoreCase);
        return match.Success ? match.Value.ToUpperInvariant() : null;
    }

    public string? ExtractIndividualProGresNo(string text)
    {
        var match = Regex.Match(text, AppConstants.IndividualProGresRegex, RegexOptions.IgnoreCase);
        return match.Success ? match.Value.ToUpperInvariant() : null;
    }

    public string? ExtractFcnNo(string text)
    {
        var labeled = Regex.Match(text, AppConstants.FcnLabeledRegex, RegexOptions.IgnoreCase);
        if (labeled.Success)
            return labeled.Groups[1].Value;

        var standalone = Regex.Match(text, AppConstants.FcnStandaloneRegex);
        return standalone.Success ? standalone.Value : null;
    }

    public string? ExtractMohaNo(string text)
    {
        var match = Regex.Match(text, AppConstants.MohaIdRegex);
        return match.Success ? match.Value : null;
    }

    public string? ExtractPaperSerialNo(string text)
    {
        var match = Regex.Match(text, AppConstants.PaperSerialRegex, RegexOptions.IgnoreCase);
        return match.Success ? Regex.Replace(match.Value.ToUpperInvariant(), @"\s+", " ").Trim() : null;
    }

    public string? ExtractSex(string text)
    {
        var match = Regex.Match(text, @"\b(Male|Female)\b", RegexOptions.IgnoreCase);
        if (match.Success)
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(match.Value.ToLowerInvariant());

        return null;
    }

    public string? ExtractOriginCountry(string text)
    {
        return Regex.IsMatch(text, @"\bMyanmar\b", RegexOptions.IgnoreCase)
            ? AppConstants.DefaultOriginCountry
            : null;
    }

    public List<string> ExtractNormalizedDates(string text)
    {
        var results = new List<string>();
        var matches = Regex.Matches(text, AppConstants.DatePatternRegex);

        foreach (Match match in matches)
        {
            if (DateOnly.TryParseExact(
                match.Value.Trim(),
                SupportedDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
            {
                results.Add(parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            else
            {
                results.Add(match.Value.Trim());
            }
        }

        return results;
    }

    private static string? ExtractCampAddress(string allText, IReadOnlyList<string> lines)
    {
        var campLine = lines.FirstOrDefault(l => l.Contains("Camp", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(campLine))
        {
            var match = Regex.Match(campLine, @"(Camp\s*\d+[^,\r\n]*)", RegexOptions.IgnoreCase);
            if (match.Success)
                return match.Groups[1].Value.Trim();
        }

        var fallback = Regex.Match(allText, @"(Camp\s*\d+\s*(?:\([^)]+\))?(?:-[A-Za-z0-9]+)?)", RegexOptions.IgnoreCase);
        return fallback.Success ? fallback.Groups[1].Value.Trim() : null;
    }

    private static int? ExtractFamilySize(string allText)
    {
        var match = Regex.Match(allText, @"(?:Family\s*Size|Size|Members)[:\s#-]*(\d{1,2})\b", RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out int size))
            return size;

        return null;
    }

    private OcrDraftPayload? TryParseFamilyMemberRow(string line, string? fcnNo, string? caseNo)
    {
        var indProGres = ExtractIndividualProGresNo(line);
        var moha = ExtractMohaNo(line);

        if (indProGres is null && moha is null)
            return null;

        var dates = ExtractNormalizedDates(line);
        var sexMatch = Regex.Match(line, @"\b([MF])\b");
        var relMatch = Regex.Matches(line, @"\b[A-Z]{2,3}\b")
            .Select(m => m.Value)
            .FirstOrDefault(code => ValidRelationshipCodes.Contains(code));

        string cleaned = line;
        if (indProGres is not null) cleaned = cleaned.Replace(indProGres, " ");
        if (moha is not null) cleaned = cleaned.Replace(moha, " ");
        cleaned = Regex.Replace(cleaned, AppConstants.DatePatternRegex, " ");
        cleaned = Regex.Replace(cleaned, @"^\s*\d{1,2}\s+", " ");
        cleaned = Regex.Replace(cleaned, @"\b(FP|WIF|HUS|SON|DAU|GCM|GCF|NEP|NIE|BRO|SIS|MOT|FAT|OTH|M|F|A|I|D)\b", " ");
        cleaned = CleanAsciiName(cleaned);

        var memberDraft = new OcrDraftPayload
        {
            DocumentType = DocumentType.IndividualSmartCard,
            RawText = line,
            FCNNo = fcnNo,
            FamilyProGresNo = caseNo,
            IndividualProGresNo = indProGres,
            MoHANo = moha,
            FullName = IsLikelyValidName(cleaned) ? cleaned : null,
            DateOfBirthText = dates.FirstOrDefault(),
            Sex = sexMatch.Success ? sexMatch.Groups[1].Value : null,
            RelToFP = relMatch,
            Status = "A",
            OriginCountry = AppConstants.DefaultOriginCountry
        };

        ApplySmartCardValidationFlags(memberDraft);
        return memberDraft;
    }

    private static void ExtractSmartCardNames(IReadOnlyList<string> lines, OcrDraftPayload draft)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];

            if (draft.FullName is null && line.StartsWith("Name", StringComparison.OrdinalIgnoreCase))
            {
                draft.FullName = ExtractValueForLabelLine(lines, i);
            }
            else if (draft.FathersName is null && line.StartsWith("Father", StringComparison.OrdinalIgnoreCase))
            {
                draft.FathersName = ExtractValueForLabelLine(lines, i);
            }
            else if (draft.MothersName is null && line.StartsWith("Mother", StringComparison.OrdinalIgnoreCase))
            {
                draft.MothersName = ExtractValueForLabelLine(lines, i);
            }
        }
    }

    private static string? ExtractValueForLabelLine(IReadOnlyList<string> lines, int labelIndex)
    {
        // Prefer the next line first because card layouts place values on the line below labels
        // (e.g., "Mother's Name: ( STRIÄ" followed by "Fatema").
        if (labelIndex + 1 < lines.Count)
        {
            var nextCleaned = CleanAsciiName(lines[labelIndex + 1]);
            if (IsLikelyValidName(nextCleaned))
                return nextCleaned;
        }

        // Fallback to inline value after ':' only if it isn't just label/parenthesis noise
        var inline = ExtractAfterColon(lines[labelIndex]);
        if (!string.IsNullOrWhiteSpace(inline))
        {
            var cleanedInline = CleanAsciiName(inline);
            if (IsLikelyValidName(cleanedInline))
                return cleanedInline;
        }

        return null;
    }

    private static void ApplySmartCardValidationFlags(OcrDraftPayload draft)
    {
        if (string.IsNullOrWhiteSpace(draft.FCNNo))
            draft.LowConfidenceFields.Add(nameof(draft.FCNNo));

        if (string.IsNullOrWhiteSpace(draft.FullName))
            draft.LowConfidenceFields.Add(nameof(draft.FullName));

        if (string.IsNullOrWhiteSpace(draft.MoHANo) || draft.MoHANo.Length != AppConstants.RequiredMohaLength)
            draft.LowConfidenceFields.Add(nameof(draft.MoHANo));

        if (string.IsNullOrWhiteSpace(draft.IndividualProGresNo))
            draft.LowConfidenceFields.Add(nameof(draft.IndividualProGresNo));

        if (string.IsNullOrWhiteSpace(draft.FamilyProGresNo))
            draft.LowConfidenceFields.Add(nameof(draft.FamilyProGresNo));

        if (string.IsNullOrWhiteSpace(draft.DateOfBirthText))
            draft.LowConfidenceFields.Add(nameof(draft.DateOfBirthText));
    }

    private static string? ExtractAfterColon(string input)
    {
        var idx = input.IndexOf(':');
        return idx >= 0 ? input[(idx + 1)..].Trim() : null;
    }

    private static string CleanAsciiName(string raw)
    {
        // If parentheses exist on a label line like "( STRIÄ", drop parenthetical OCR artifacts
        var withoutParentheticals = Regex.Replace(raw, @"\([^)]*\)", " ");
        var withoutBrackets = Regex.Replace(withoutParentheticals, @"[\[\]{}]", " ");
        var asciiOnly = Regex.Replace(withoutBrackets, @"[^\x20-\x7E]", " ");
        return Regex.Replace(asciiOnly, @"\s+", " ").Trim();
    }

    private static bool IsLikelyValidName(string candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
            return false;

        if (!Regex.IsMatch(candidate, @"^[A-Za-z][A-Za-z\s.'-]{1,60}$"))
            return false;

        // Reject all-caps short OCR fragments or known label/noise words (e.g., "STRI")
        var words = candidate.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            var trimmedWord = word.Trim('.', '\'', '-');
            if (trimmedWord.Length == 0)
                continue;

            if (NoiseTokens.Contains(trimmedWord))
                return false;

            bool isAllUpper = trimmedWord.All(char.IsUpper);
            if (isAllUpper && trimmedWord.Length <= 5)
                return false;
        }

        return true;
    }
}