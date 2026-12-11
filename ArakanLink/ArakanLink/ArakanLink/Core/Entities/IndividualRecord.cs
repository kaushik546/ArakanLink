using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using ArakanLink.Core.Enums;

namespace ArakanLink.Core.Entities
{
    public class IndividualRecord
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        // Relational link to FamilyAttestation
        public Guid? FamilyAttestationId { get; set; }
        public FamilyAttestation? FamilyAttestation { get; set; }

        // Identifiers
        [Required, MaxLength(32)]
        public string FCNNo { get; set; } = string.Empty; // Family Counting Number (e.g., 221273)

        [MaxLength(32)]
        public string? FamilyProGresNo { get; set; } // Top header on Smart Card (e.g., P57-17C19789)

        [MaxLength(32)]
        public string? IndividualProGresNo { get; set; } // Below photo on Smart Card (e.g., P57-00072333)

        [MaxLength(17)]
        public string? MoHANo { get; set; } // 17-digit MoHA ID (e.g., 14220171026155324)

        // Personal & Household Details
        [Required, MaxLength(150)]
        public string FullName { get; set; } = string.Empty; // e.g., Abdul Amin

        [Required, MaxLength(150)]
        public string FullNameNormalized { get; set; } = string.Empty; // Uppercase trimmed for fast prefix search

        public DateOnly? DateOfBirth { get; set; } // ISO-8601 date (e.g., 2007-01-01)

        [Required, MaxLength(10)]
        public string Sex { get; set; } = string.Empty; // M / F / Male / Female

        [MaxLength(16)]
        public string? RelToFP { get; set; } // FP, WIF, SON, DAU, GCM, NEP, etc.

        [Required, MaxLength(16)]
        public string Status { get; set; } = "A"; // A = Active, I = Inactive, D = Deceased

        [MaxLength(150)]
        public string? FathersName { get; set; } // e.g., Balal

        [MaxLength(150)]
        public string? MothersName { get; set; } // e.g., Fatema

        [Required, MaxLength(64)]
        public string OriginCountry { get; set; } = "Myanmar";

        public DateOnly? IssuedDate { get; set; } // Smart card issue date

        [MaxLength(255)]
        public string? PortraitPath { get; set; } // Relative path inside vault_media/

        // Audit & Phase 2 Sync Metadata
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
        public bool IsDeleted { get; set; }
        public SyncState SyncStatus { get; set; } = SyncState.LocalOnly;
    }
}
