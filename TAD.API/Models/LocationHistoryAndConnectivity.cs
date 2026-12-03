using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to Location_hist_tbl - log of iCam deployment/site moves over
    // time. Hist_ID was added as a surrogate key.
    [Table("Location_hist_tbl")]
    public class LocationHistory
    {
        [Key]
        [Column("Hist_ID")]
        public int HistId { get; set; } // added surrogate key

        [Required]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [Column("Loc_code")]
        public int? LocCode { get; set; }

        [MaxLength(255)]
        [Column("Loc_descr")]
        public string LocDescr { get; set; }

        [MaxLength(50)]
        [Column("Site_type")]
        public string SiteType { get; set; }

        [MaxLength(20)]
        [Column("Site_status")]
        public string SiteStatus { get; set; }

        [Column("Date")]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [Required]
        [Column("Usr_ID")]
        public int UsrId { get; set; }

        [MaxLength(100)]
        [Column("TMT_email")]
        public string TmtEmail { get; set; }
    }

    // Maps to Connectivity_tbl - network configuration history for each
    // iCam unit. Conn_ID was added as a surrogate key; "3G_IP" was renamed
    // to ThreeGIp because SQL/C# identifiers cannot start with a digit.
    [Table("Connectivity_tbl")]
    public class Connectivity
    {
        [Key]
        [Column("Conn_ID")]
        public int ConnId { get; set; } // added surrogate key

        [Required]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [MaxLength(45)]
        [Column("WiFi_IP")]
        public string WiFiIp { get; set; }

        [MaxLength(45)]
        [Column("Ethernet_IP")]
        public string EthernetIp { get; set; }

        [MaxLength(45)]
        [Column("LAN_IP")]
        public string LanIp { get; set; }

        [MaxLength(45)]
        [Column("ThreeG_IP")]
        public string ThreeGIp { get; set; } // renamed from "3G_IP"

        [Column("Date")]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [MaxLength(100)]
        public string Trigger { get; set; }
    }
}
