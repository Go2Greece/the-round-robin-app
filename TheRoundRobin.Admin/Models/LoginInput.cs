using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

/// <summary>What the sign-in form posts back. There is one administrator, so no username.</summary>
public class LoginInput
{
    [Required(ErrorMessage = "Enter the administrator password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
