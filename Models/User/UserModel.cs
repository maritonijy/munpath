using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using MunPath.Models.Roles;

namespace MunPath.Models.User
{
    [Table("User")]
    public class UserModel
    {
        public int Id {get; set;}

        [Required]
        [StringLength(50)]
        [Column("first_name")]
        public string FirstName {get; set;} = string.Empty;

        [Required]
        [StringLength(50)]
        [Column("last_name")]
        public string LastName {get; set;} = string.Empty;

        [Required]
        [StringLength(254)]
        [Column("email")]
        public string Email {get; set;} = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Column("password")]
        public string PasswordHash {get; set;} = string.Empty;

        [Column("email_verified")]
        public bool EmailVerified { get; set; } = false;

        [Column("profile_picture")]
        public byte[]? ProfilePicture { get; set; }

        //foreign key of role
        [Column("role_name")]
        public string RoleName {get; set;} = string.Empty;

        [ForeignKey(nameof(RoleName))]

        public RoleModel Role {get; set;} = null!;
        /// <summary>Administrators can deactivate an account without deleting its records.</summary>
        [Column("created_at_utc")]
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>The school named by the student at registration. Null for older accounts.</summary>
        [Column("school_id")]
        public int? SchoolId { get; set; }

        [ForeignKey(nameof(SchoolId))]
        public MunPath.Models.Admin.SchoolModel? School { get; set; }
        

        
    }



}
