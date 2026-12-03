using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to Location_tbl in the wireframe.
    [Table("Location_tbl")]
    public class Location
    {
        [Key]
        [Column("Loc_ID")]
        public int LocId { get; set; }

        [Required]
        [Column("Loc_code")]
        public int LocCode { get; set; }

        [Required, MaxLength(100)]
        [Column("Loc_name")]
        public string LocName { get; set; }

        [MaxLength(255)]
        [Column("Loc_descr")]
        public string LocDescr { get; set; }

        [MaxLength(100)]
        public string Suburb { get; set; }

        [MaxLength(20)]
        public string Region { get; set; }  // Central, COCT

        [MaxLength(50)]
        [Column("Site_type")]
        public string SiteType { get; set; } // Fixed, Mobile, Red Light, Average Speed

        [MaxLength(50)]
        [Column("Meas_type")]
        public string MeasType { get; set; } //Laser, Radar

        [MaxLength(10)]
        public string Direction { get; set; } // e.g. "E>W", "N>S", "W>E", "S>N"
    }
}
