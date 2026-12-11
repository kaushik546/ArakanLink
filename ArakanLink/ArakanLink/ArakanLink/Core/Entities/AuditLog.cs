using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ArakanLink.Core.Entities
{
    public class AuditLog
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required, MaxLength(32)]
        public string EntityType { get; set; } = string.Empty; // "Individual" or "Family"

        [Required]
        public Guid EntityId { get; set; }

        [Required, MaxLength(24)]
        public string Action { get; set; } = string.Empty; // CREATE, UPDATE, OCR_VERIFY, BULK_IMPORT, DELETE

        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }
}
