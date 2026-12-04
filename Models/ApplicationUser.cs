using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace API_Advanced_Assignment.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;
}