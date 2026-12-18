using ArakanLink.Core.Constants;
using ArakanLink.Core.Enums;
using ArakanLink.Core.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ArakanLink.Infrastructure.Ocr;

public class DocumentRegexParser
{
    private static readonly string[] SupportedDateFormats =
    [
        "dd-MMM-yyyy",
        "dd MMM yyyy",
        "d-MMM-yyyy",
        "d MMM yyyy",
        "yyyy-MM-dd",
        "dd-MM-yyyy",
        "dd/MM/yyyy",
        "MM/dd/yyyy"
    ];

    private static readonly HashSet<string> ValidRelationshipCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "FP", "WIF", "HUS", "SON", "DAU", "GCM", "GCF", "NEP", "NIE", "BRO", "SIS", "MOT", "FAT", "OTH"
    };

    private static readonly HashSet<string> LabelOrNoiseWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "NAME", "FATHER", "FATHERS", "FATHER'S", "MOTHER", "MOTHERS", "MOTHER'S",
        "SEX", "MALE", "FEMALE", "DATE", "OF", "BIRTH", "ISSUED", "ORIGIN", "COUNTRY",
        "MYANMAR", "UNHCR", "FCN", "PROGRES", "MOHA", "NO", "STRI", "THE", "AGENCY"
    };

    public OcrDraftPayload Parse(DocumentType documentType, string allText, IReadOnlyList<string> lines)
    {
        return documentType == DocumentType.IndividualSmartCard
            ? ParseIndividualSmartCard(allText, lines)
            : ParseFamilyAttestationSheet(allText, lines);
    }

    public OcrDraftPayload ParseIndividualSmartCard(string allText, IReadOnlyList<string> lines)
    {
        string normalizedText = NormalizeOcrText(allText);
        var normalizedLines = lines
            .Select(NormalizeOcrText)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        var draft = new OcrDraftPayload
        {
            DocumentType = DocumentType.IndividualSmartCard,
            RawText = allText,
            FamilyProGresNo = ExtractFamilyProGresNo(normalizedText),
            IndividualProGresNo = ExtractIndividualProGresNo(normalizedText),
            FCNNo = ExtractFcnNo(normalizedText),
            MoHANo = ExtractMohaNo(normalizedText),
            Sex = ExtractSex(normalizedText),
            OriginCountry = ExtractOriginCountry(normalizedText)
        };

        var dates = ExtractNormalizedDates(normalizedText);
        if (dates.Count >= 1)
        {
            draft.DateOfBirthText = dates[0];
        }

        if (dates.Count >= 2)
        {
            draft.IssuedDateText = dates[1];
        }

        ExtractSmartCardNames(normalizedLines, draft);
        ApplySmartCardValidationFlags(draft);

        return draft;
    }

    public OcrDraftPayload ParseFamilyAttestationSheet(string allText, IReadOnlyList<string> lines)
    {
        string normalizedText = NormalizeOcrText(allText);
        var normalizedLines = lines
            .Select(NormalizeOcrText)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        var draft = new OcrDraftPayload
        {
            DocumentType = DocumentType.FamilyAttestationSheet,
            RawText = allText,
            FCNNo = ExtractFcnNo(normalizedText),
            CaseNo = ExtractFamilyProGresNo(normalizedText),
            PaperSerialNo = ExtractPaperSerialNo(normalizedText),
            CampAddress = ExtractCampAddress(normalizedText, normalizedLines),
            FamilySize = ExtractFamilySize(normalizedText)
        };

        foreach (var line in normalizedLines)
        {
            var member = TryParseFamilyMemberRow(line, draft.FCNNo, draft.CaseNo);
            if (member is not null)
            {
                draft.ParsedMembers.Add(member);
            }
        }

        if (string.IsNullOrWhiteSpace(draft.FCNNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FCNNo));
        }

        if (string.IsNullOrWhiteSpace(draft.CaseNo) || !HasKnownProGresPrefix(draft.CaseNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.CaseNo));
        }

        if (string.IsNullOrWhiteSpace(draft.CampAddress))
        {
            draft.LowConfidenceFields.Add(nameof(draft.CampAddress));
        }

        if (!draft.FamilySize.HasValue || draft.FamilySize.Value <= 0)
        {
            draft.LowConfidenceFields.Add(nameof(draft.FamilySize));
        }

        return draft;
    }

    public string? ExtractFamilyProGresNo(string text)
    {
        var match = Regex.Match(text, AppConstants.FamilyProGresRegex, RegexOptions.IgnoreCase);
        return match.Success ? CleanIdToken(match.Value) : null;
    }

    public string? ExtractIndividualProGresNo(string text)
    {
        var match = Regex.Match(text, AppConstants.IndividualProGresRegex, RegexOptions.IgnoreCase);
        return match.Success ? CleanIdToken(match.Value) : null;
    }

    public bool HasKnownProGresPrefix(string? proGresId)
    {
        if (string.IsNullOrWhiteSpace(proGresId))
        {
            return false;
        }

        int dashIndex = proGresId.IndexOf('-');
        if (dashIndex != 3)
        {
            return false;
        }

        string prefix = proGresId[..3];
        return AppConstants.KnownProGresPrefixes.Contains(prefix);
    }

    public string? ExtractFcnNo(string text)
    {
        var labeled = Regex.Match(text, AppConstants.FcnLabeledRegex, RegexOptions.IgnoreCase);
        if (labeled.Success)
        {
            return labeled.Groups[1].Value;
        }

        foreach (Match match in Regex.Matches(text, AppConstants.FcnStandaloneRegex))
        {
            string val = match.Value;
            if (int.TryParse(val, out int num) && num is >= 1900 and <= 2099)
            {
                continue;
            }
            return val;
        }

        return null;
    }

    public string? ExtractMohaNo(string text)
    {
        var compactDigits = Regex.Replace(text, @"(?<=\d)\s+(?=\d)", string.Empty);
        var match = Regex.Match(compactDigits, AppConstants.MohaIdRegex);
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
        {
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(match.Value.ToLowerInvariant());
        }

        if (Regex.IsMatch(text, @"\bSex\b[^\r\n]*\bM\b", RegexOptions.IgnoreCase))
        {
            return "Male";
        }

        if (Regex.IsMatch(text, @"\bSex\b[^\r\n]*\bF\b", RegexOptions.IgnoreCase))
        {
            return "Female";
        }

        return null;
    }

    public string? ExtractOriginCountry(string text)
    {
        return Regex.IsMatch(text, @"\bMyanmar\b", RegexOptions.IgnoreCase) ? AppConstants.DefaultOriginCountry : null;
    }

    public List<string> ExtractNormalizedDates(string text)
    {
        var results = new List<string>();
        var matches = Regex.Matches(text, AppConstants.DatePatternRegex);

        foreach (Match match in matches)
        {
            string raw = Regex.Replace(match.Value.Trim(), @"\s+", " ");
            if (DateOnly.TryParseExact(raw, SupportedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            {
                results.Add(parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            else if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fallbackDate))
            {
                results.Add(fallbackDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            else
            {
                results.Add(raw);
            }
        }

        return results;
    }

    private static string NormalizeOcrText(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return Regex.Replace(input, @"[ \t]+", " ").Trim();
    }

    private static string CleanIdToken(string raw)
    {
        return Regex.Replace(raw.ToUpperInvariant(), @"\s+", string.Empty);
    }

    private static string? ExtractCampAddress(string allText, IReadOnlyList<string> lines)
    {
        var campLine = lines.FirstOrDefault(l => l.Contains("Camp", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(campLine))
        {
            var match = Regex.Match(campLine, @"(Camp\s*\d+[^,\r\n]*)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        var fallback = Regex.Match(allText, @"(Camp\s*\d+\s*(?:\([^)]+\))?(?:-[A-Za-z0-9]+)?)", RegexOptions.IgnoreCase);
        return fallback.Success ? fallback.Groups[1].Value.Trim() : null;
    }

    private static int? ExtractFamilySize(string allText)
    {
        var match = Regex.Match(allText, @"(?:Family\s*Size|Size|Members)[:\s#-]*(\d{1,2})\b", RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups[1].Value, out int size))
        {
            return size;
        }

        return null;
    }

    private OcrDraftPayload? TryParseFamilyMemberRow(string line, string? fcnNo, string? caseNo)
    {
        var indProGres = ExtractIndividualProGresNo(line);
        var moha = ExtractMohaNo(line);

        if (indProGres is null && moha is null)
        {
            return null;
        }

        var dates = ExtractNormalizedDates(line);
        var sexMatch = Regex.Match(line, @"\b([MF])\b");
        var relMatch = Regex.Matches(line, @"\b[A-Z]{2,3}\b")
            .Select(m => m.Value)
            .FirstOrDefault(code => ValidRelationshipCodes.Contains(code));

        string cleaned = line;
        if (indProGres is not null)
        {
            cleaned = cleaned.Replace(indProGres, " ", StringComparison.OrdinalIgnoreCase);
        }

        if (moha is not null)
        {
            cleaned = cleaned.Replace(moha, " ", StringComparison.OrdinalIgnoreCase);
        }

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

            if (draft.FullName is null && Regex.IsMatch(line, @"^Name\b", RegexOptions.IgnoreCase))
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
        for (int offset = 1; offset <= 2 && labelIndex + offset < lines.Count; offset++)
        {
            var candidateLine = lines[labelIndex + offset];
            if (Regex.IsMatch(candidateLine, @"^(Name|Date of|Sex|Origin|Issued|Father|Mother)\b", RegexOptions.IgnoreCase))
            {
                break;
            }

            var cleaned = CleanAsciiName(candidateLine);
            if (IsLikelyValidName(cleaned))
            {
                return cleaned;
            }
        }

        var inline = ExtractAfterColon(lines[labelIndex]);
        if (!string.IsNullOrWhiteSpace(inline))
        {
            var cleanedInline = CleanAsciiName(inline);
            if (IsLikelyValidName(cleanedInline))
            {
                return cleanedInline;
            }
        }

        return null;
    }

    private void ApplySmartCardValidationFlags(OcrDraftPayload draft)
    {
        if (string.IsNullOrWhiteSpace(draft.FCNNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FCNNo));
        }

        if (string.IsNullOrWhiteSpace(draft.FullName) || IsSingleShortToken(draft.FullName))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FullName));
        }

        if (string.IsNullOrWhiteSpace(draft.MoHANo) || draft.MoHANo.Length != AppConstants.RequiredMohaLength)
        {
            draft.LowConfidenceFields.Add(nameof(draft.MoHANo));
        }

        if (string.IsNullOrWhiteSpace(draft.IndividualProGresNo) || !HasKnownProGresPrefix(draft.IndividualProGresNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.IndividualProGresNo));
        }

        if (string.IsNullOrWhiteSpace(draft.FamilyProGresNo) || !HasKnownProGresPrefix(draft.FamilyProGresNo))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FamilyProGresNo));
        }

        if (string.IsNullOrWhiteSpace(draft.DateOfBirthText))
        {
            draft.LowConfidenceFields.Add(nameof(draft.DateOfBirthText));
        }

        if (string.IsNullOrWhiteSpace(draft.FathersName) || IsSingleShortToken(draft.FathersName))
        {
            draft.LowConfidenceFields.Add(nameof(draft.FathersName));
        }

        if (string.IsNullOrWhiteSpace(draft.MothersName) || IsSingleShortToken(draft.MothersName))
        {
            draft.LowConfidenceFields.Add(nameof(draft.MothersName));
        }
    }

    private static bool IsSingleShortToken(string value)
    {
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1 && parts[0].Length <= 3;
    }

    private static string? ExtractAfterColon(string input)
    {
        var idx = input.IndexOf(':');
        return idx >= 0 ? input[(idx + 1)..].Trim() : null;
    }

    private static string CleanAsciiName(string raw)
    {
        var withoutParentheticals = Regex.Replace(raw, @"\([^)]*\)", " ");
        var withoutBrackets = Regex.Replace(withoutParentheticals, @"[\[\]{}]", " ");
        var asciiOnly = Regex.Replace(withoutBrackets, @"[^\x20-\x7E]", " ");
        return Regex.Replace(asciiOnly, @"\s+", " ").Trim();
    }

    private static bool IsLikelyValidName(string candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        if (!Regex.IsMatch(candidate, @"^[A-Za-z][A-Za-z\s.'-]{1,60}$"))
        {
            return false;
        }

        var words = candidate.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int validWordCount = 0;

        foreach (var word in words)
        {
            var trimmedWord = word.Trim('.', '\'', '-');
            if (trimmedWord.Length == 0)
            {
                continue;
            }

            if (LabelOrNoiseWords.Contains(trimmedWord))
            {
                return false;
            }

            bool isAllUpper = trimmedWord.All(char.IsUpper);
            if (isAllUpper && trimmedWord.Length <= 5)
            {
                return false;
            }

            validWordCount++;
        }

        return validWordCount > 0;
    }
}