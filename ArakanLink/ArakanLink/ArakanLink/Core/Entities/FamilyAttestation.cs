using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using ArakanLink.Core.Enums;

namespace ArakanLink.Core.Entities
{
    public class FamilyAttestation
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required, MaxLength(32)]
        public string FCNNo { get; set; } = string.Empty; // e.g., 220290 / 211189

        [Required, MaxLength(32)]
        public string CaseNo { get; set; } = string.Empty; // Matches FamilyProGresNo, e.g., P57-17C18806

        public int FamilySize { get; set; } = 1; // Declared headcount on attestation sheet

        [Required, MaxLength(200)]
        public string CampAddress { get; set; } = string.Empty; // e.g., Camp 14 (Hakimpara)-A

        [MaxLength(32)]
        public string? PaperSerialNo { get; set; } // e.g., BA 13213444

        [MaxLength(255)]
        public string? DocumentImagePath { get; set; } // Relative path inside vault_media/

        // Navigation property for household members
        public ICollection<IndividualRecord> Members { get; set; } = new List<IndividualRecord>();

        // Audit & Phase 2 Sync Metadata
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
        public bool IsDeleted { get; set; }
        public SyncState SyncStatus { get; set; } = SyncState.LocalOnly;
    }
}
