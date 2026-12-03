using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to Service_hist_tbl - the "Engineering Logs" of the proposal
    // (section 3.1): maintenance reports, configuration changes, repair
    // history. Hist_ID and Date were added: the wireframe grouped this
    // table under "Activity logging tables" but did not give it its own
    // key or a timestamp to order entries by.
    [Table("Service_hist_tbl")]
    public class ServiceHistory
    {
        [Key]
        [Column("Hist_ID")]
        public int HistId { get; set; } // added surrogate key

        [Required]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [MaxLength(20)]
        [Column("iCam_type")]
        public string ICamType { get; set; }

        [Column("Component_change")]
        public bool ComponentChange { get; set; }

        [Required]
        [Column("Usr_ID")]
        public int UsrId { get; set; }

        [Column("Work_done")]
        public string WorkDone { get; set; }

        [Column("Date")]
        public DateTime Date { get; set; } = DateTime.UtcNow; // added
    }

    // ADDED TABLE - not part of the original wireframe. Required by
    // TAD_Updated_Proposal.docx section 7 ("Comprehensive audit logs of
    // user activity") and section 3.1 ("change log/updates: who, what,
    // when, why"). Populated automatically by Services/AuditService.cs
    // whenever a controller creates, updates, or deletes a record.
    [Table("Audit_Log_tbl")]
    public class AuditLog
    {
        [Key]
        [Column("Audit_ID")]
        public int AuditId { get; set; }

        [Required, MaxLength(50)]
        public string TableName { get; set; }

        [Required, MaxLength(50)]
        public string RecordId { get; set; }

        [Required, MaxLength(10)]
        public string Action { get; set; } // CREATE | UPDATE | DELETE

        [Required]
        [Column("Usr_ID")]
        public int UsrId { get; set; }

        public DateTime ChangedDate { get; set; } = DateTime.UtcNow;

        public string OldValues { get; set; } // JSON snapshot before the change
        public string NewValues { get; set; } // JSON snapshot after the change
    }
}
