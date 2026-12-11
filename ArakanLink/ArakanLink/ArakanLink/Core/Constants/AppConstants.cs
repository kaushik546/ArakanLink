using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Constants
{
    public static class AppConstants
    {
        // Confirmed Bangladesh Rohingya proGres registration-site prefixes (used for confidence checks)
        public static readonly HashSet<string> KnownProGresPrefixes = new(StringComparer.OrdinalIgnoreCase)
        {
            "P57",
            "P58", 
            "HP9",
            "STJ",
            "KAS",
            "T67"
        };

        // 3-character alphanumeric prefix starting with a letter (covers P57, P58, HP9, STJ, KAS, T67, and other BD site codes)
        public const string ProGresPrefixPattern = @"[A-Z][A-Z0-9]{2}";

        // Family / Case proGres ID (e.g., P57-17C19789, T67-17C93813, STJ-18C01234)
        public const string FamilyProGresRegex = @"\b[A-Z][A-Z0-9]{2}\s*-\s*\d{2}\s*[A-Za-z]\s*\d{4,7}\b";

        // Individual proGres ID (e.g., P57-00072333, KAS-00056493, STJ-00167600, T67-00131519)
        public const string IndividualProGresRegex = @"\b[A-Z][A-Z0-9]{2}\s*-\s*\d{7,9}\b";

        public const string AnyProGresRegex = FamilyProGresRegex + "|" + IndividualProGresRegex;

        public const string MohaIdRegex = @"\b\d{17}\b";
        public const string FcnLabeledRegex = @"(?:FCN|Family\s*Counting\s*No)[:\s#-]*(\d{5,8})\b";
        public const string FcnStandaloneRegex = @"\b\d{5,8}\b";
        public const string PaperSerialRegex = @"\b[A-Z]{2}\s?\d{8}\b";
        public const string DatePatternRegex = @"\b\d{1,2}[-/\s][A-Za-z]{3,9}[-/\s]\d{4}\b|\b\d{4}-\d{2}-\d{2}\b|\b\d{1,2}[-/]\d{1,2}[-/]\d{4}\b";

        // Media & Vault constants
        public const string VaultMediaFolderName = "vault_media";
        public const string OcrTempFolderName = "ocr_temp";
        public const string DefaultOriginCountry = "Myanmar";
        public const int RequiredMohaLength = 17;
    }
}
