using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TAD.API.Models
{
    // Maps to User_tbl in the wireframe.
    // Username / PasswordHash / PasswordSalt / IsActive / CreatedDate were
    // added: the wireframe models the user's profile and permission level
    // but not the credentials needed to actually authenticate against the
    // API (proposal section 3.1, "Admin Panel: User and role management").
    [Table("User_tbl")]
    public class User
    {
        [Key]
        [Column("Usr_ID")]
        public int UsrId { get; set; }

        [Required, MaxLength(50)]
        public string Username { get; set; } // added

        [Required]
        public byte[] PasswordHash { get; set; } // added: PBKDF2 hash

        [Required]
        public byte[] PasswordSalt { get; set; } // added: PBKDF2 salt

        [Required, MaxLength(50)]
        public string Name { get; set; }

        [Required, MaxLength(50)]
        public string Surname { get; set; }

        [Required, MaxLength(100)]
        [Column("TMT_email")]
        public string TmtEmail { get; set; }

        [MaxLength(50)]
        public string Department { get; set; }

        [MaxLength(100)]
        public string Location { get; set; }

        // One of: Enforcement | Operations | Engineer | Admin - see Helpers/Roles.cs
        [Required, MaxLength(20)]
        [Column("Permission_lvl")]
        public string PermissionLevel { get; set; }

        public bool IsActive { get; set; } = true; // added: soft-disable instead of hard delete

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow; // added
    }
}
