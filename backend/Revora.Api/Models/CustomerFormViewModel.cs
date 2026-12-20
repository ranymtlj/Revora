using System.ComponentModel.DataAnnotations;

namespace Revora.Api.Models;

public class CustomerFormViewModel
{
    public int CustomerId { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    // "string?" on purpose: a plain "string" is treated as required by MVC
    [Phone]
    public string? Phone { get; set; }

    public string? CompanyName { get; set; }
}