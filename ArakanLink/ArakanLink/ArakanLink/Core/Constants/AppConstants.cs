using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Constants
{
    public static class AppConstants
    {
        // Regex patterns for UNHCR Smart Cards & Family Attestation Sheets
        public const string FamilyProGresRegex = @"\b[A-Z]\d{2}-\d{2}[A-Za-z]\d{5}\b";
        public const string IndividualProGresRegex = @"\b[A-Z]\d{2}-\d{8}\b";
        public const string AnyProGresRegex = @"\b[A-Z]\d{2}-\d{2}[A-Za-z]\d{5}\b|\b[A-Z]\d{2}-\d{8}\b";
        public const string MohaIdRegex = @"\b\d{17}\b";
        public const string FcnLabeledRegex = @"(?:FCN|Family\s*Counting\s*No)[:\s#-]*(\d{5,8})\b";
        public const string FcnStandaloneRegex = @"\b\d{5,8}\b";
        public const string PaperSerialRegex = @"\b[A-Z]{2}\s?\d{8}\b";
        public const string DatePatternRegex = @"\b\d{2}-[A-Za-z]{3}-\d{4}\b|\b\d{2}\s+[A-Za-z]{3}\s+\d{4}\b";

        // Media & Vault constants
        public const string VaultMediaFolderName = "vault_media";
        public const string OcrTempFolderName = "ocr_temp";
        public const string DefaultOriginCountry = "Myanmar";
        public const int RequiredMohaLength = 17;
    }
}
