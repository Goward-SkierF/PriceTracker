using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models.Entities;

public class Subscription
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment Apartment { get; set; } = null!;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

