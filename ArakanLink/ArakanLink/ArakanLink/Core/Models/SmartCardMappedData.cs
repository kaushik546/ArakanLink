using System;
using System.Collections.Generic;
using System.Text;

namespace ArakanLink.Core.Models
{
    public class SmartCardMappedData
    {
        public string? FamilyProGresNo { get; set; }     // Top header ID (e.g., P57-17C19789)
        public string? IndividualProGresNo { get; set; } // Below photo ID (e.g., P57-00072333)
        public string? FcnNo { get; set; }               // Family Counting Number (e.g., 221273)
        public string? MohaNo { get; set; }              // 17-digit MoHA ID (e.g., 14220171026155324)
        public string? FullName { get; set; }            // e.g., Abdul Amin
        public string? DateOfBirth { get; set; }         // e.g., 01-Jan-2007
        public string? Sex { get; set; }                 // e.g., Male
        public string? OriginCountry { get; set; }       // e.g., Myanmar
        public string? IssuedDate { get; set; }          // e.g., 18-Apr-2019
        public string? FathersName { get; set; }         // e.g., Balal
        public string? MothersName { get; set; }         // e.g., Fatema
        public string RawText { get; set; } = string.Empty;
    }
}
