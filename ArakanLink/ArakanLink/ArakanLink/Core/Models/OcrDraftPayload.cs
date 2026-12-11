using ArakanLink.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Models
{
    public class OcrDraftPayload
    {
        public DocumentType DocumentType { get; set; }
        public string RawText { get; set; } = string.Empty;
        public string? SourceImageTempPath { get; set; }

        // Parsed fields (editable on OcrReviewPage)
        public string? FCNNo { get; set; }
        public string? FamilyProGresNo { get; set; }
        public string? IndividualProGresNo { get; set; }
        public string? MoHANo { get; set; }
        public string? FullName { get; set; }
        public string? DateOfBirthText { get; set; }
        public string? Sex { get; set; }
        public string? RelToFP { get; set; }
        public string? Status { get; set; }
        public string? FathersName { get; set; }
        public string? MothersName { get; set; }
        public string? OriginCountry { get; set; }
        public string? IssuedDateText { get; set; }

        // Family Attestation specific fields
        public string? CaseNo { get; set; }
        public int? FamilySize { get; set; }
        public string? CampAddress { get; set; }
        public string? PaperSerialNo { get; set; }
        public List<OcrDraftPayload> ParsedMembers { get; set; } = new();

        // Tracks field names that failed regex/validation and need amber warning highlight
        public HashSet<string> LowConfidenceFields { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public bool HasLowConfidence(string fieldName) => LowConfidenceFields.Contains(fieldName);
    }
}
