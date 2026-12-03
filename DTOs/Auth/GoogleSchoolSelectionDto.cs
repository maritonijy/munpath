using System.ComponentModel.DataAnnotations;

namespace MunPath.DTOs.Auth;

public sealed class GoogleSchoolSelectionDto
{
    [Required(ErrorMessage = "Select your senior high school.")]
    public int? SchoolId { get; set; }
}
