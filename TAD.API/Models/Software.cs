using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to Software_tbl in the wireframe: the catalogue of firmware/
    // software versions available for iCam units.
    [Table("Software_tbl")]
    public class Software
    {
        [Key]
        [MaxLength(20)]
        [Column("Version_num")]
        public string VersionNumber { get; set; }

        [MaxLength(50)]
        [Column("CPK_Type")]
        public string CpkType { get; set; }

        [MaxLength(50)]
        [Column("Appl_iCam")]
        public string ApplICam { get; set; }

        [MaxLength(255)]
        public string Purpose { get; set; }

        [MaxLength(20)]
        public string Status { get; set; }

        [Column("Release_date")]
        public DateTime? ReleaseDate { get; set; }

        [Column("Appl_sys_vers")]
        public int? ApplSysVers { get; set; } // "future addition" per wireframe

        [MaxLength(255)]
        [Column("File_link")]
        public string FileLink { get; set; }
    }

    // Maps to Software_hist_tbl - the log of software/firmware changes
    // applied to a specific iCam unit over time ("Activity logging" group
    // in the wireframe). Hist_ID was added as a surrogate key.
    [Table("Software_hist_tbl")]
    public class SoftwareHistory
    {
        [Key]
        [Column("Hist_ID")]
        public int HistId { get; set; } // added surrogate key

        [Required]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [Column("Sys_ver")]
        public int? SysVer { get; set; }

        [MaxLength(20)]
        [Column("Version_num")]
        public string VersionNumber { get; set; }

        [MaxLength(50)]
        public string Type { get; set; }

        [Column("Date")]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [Required]
        [Column("Usr_ID")]
        public int UsrId { get; set; }

        [MaxLength(100)]
        [Column("TMT_email")]
        public string TmtEmail { get; set; }
    }
}
