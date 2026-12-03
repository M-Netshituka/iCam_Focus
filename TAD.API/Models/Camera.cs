using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to Camera_tbl in the TMTFOCUS wireframe (see TMTFOCUS_template.pdf).
    // ModelNumber / Status / DeploymentDate were added because they are
    // required by TAD_Updated_Proposal.docx section 4.1 (iCam Metadata) but
    // were not present in the wireframe extract.
    [Table("Camera_tbl")]
    public class Camera
    {
        [Key]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [Required, MaxLength(20)]
        [Column("iCam_type")]
        public string ICamType { get; set; } // Laser, Radar, etc.

        [MaxLength(50)]
        [Column("Hardware_ID")]
        public string HardwareId { get; set; }

        // --- added fields (not in the original wireframe) ---
        [MaxLength(50)]
        [Column("Model_Number")]
        public string ModelNumber { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } // Active, Stored, Service Center, Retired

        [Column("Deployment_Date")]
        public DateTime? DeploymentDate { get; set; }
        // --- end added fields ---

        [Column("Cal_date_last")]
        public DateTime? CalDateLast { get; set; }

        [Column("Cal_date_next")]
        public DateTime? CalDateNext { get; set; }

        [Column("Sys_ver")]
        public int? SysVer { get; set; }

        [MaxLength(100)]
        public string Owner { get; set; } // "future addition" per wireframe

        [MaxLength(255)]
        [Column("Cal_cert_link")]
        public string CalCertLink { get; set; } // link to calibration certificate document

        [Column("Loc_ID")]
        public int? LocId { get; set; }

        [ForeignKey("LocId")]
        // CHANGED FOR .NET CORE: no longer 'virtual' - see the matching
        // comment in ICamSerialComponents.cs; this project doesn't use
        // lazy-loading proxies, so plain properties are more honest here.
        public Location Location { get; set; }

        public ICamSerialComponents SerialComponents { get; set; }
    }
}
