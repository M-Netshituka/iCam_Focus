using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to iCam_serial_tbl in the wireframe - component-level serial
    // numbers belonging to a single iCam unit (one-to-one with Camera_tbl).
    [Table("iCam_serial_tbl")]
    public class ICamSerialComponents
    {
        // CHANGED FOR .NET CORE: the [ForeignKey("Camera")] annotation that
        // used to sit here was removed - the one-to-one relationship to
        // Camera is now configured a single time, via Fluent API in
        // TadDbContext.OnModelCreating, so there is only one place that
        // defines it instead of an attribute and a Fluent call both
        // describing the same relationship.
        [Key]
        [Column("iCam_srl_num")]
        public int ICamSerialNumber { get; set; }

        [MaxLength(20)]
        [Column("iCam_type")]
        public string ICamType { get; set; }

        [MaxLength(50)]
        [Column("Carrier_srl")]
        public string CarrierSrl { get; set; }

        [MaxLength(50)]
        [Column("Som_srl")]
        public string SomSrl { get; set; }

        [MaxLength(50)]
        [Column("PSU_srl")]
        public string PsuSrl { get; set; }

        [MaxLength(50)]
        [Column("RFID_srl")]
        public string RfidSrl { get; set; }

        [MaxLength(50)]
        [Column("Camera_srl")]
        public string CameraSrl { get; set; }

        [MaxLength(50)]
        [Column("SMD_srl")]
        public string SmdSrl { get; set; }

        // CHANGED FOR .NET CORE: no longer 'virtual'. Lazy-loading proxies
        // require the separate Microsoft.EntityFrameworkCore.Proxies
        // package, which this project does not reference, so a 'virtual'
        // navigation property here would do nothing but imply behaviour
        // that isn't actually enabled. Related data is loaded explicitly
        // instead, e.g. via .Include() where a controller needs it.
        public Camera Camera { get; set; }
    }
}
