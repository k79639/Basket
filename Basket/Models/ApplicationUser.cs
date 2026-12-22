using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Basket.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(50)]
    public string? DisplayName { get; set; }

    public int? GroupId { get; set; }

    public Group? Group { get; set; }
}
