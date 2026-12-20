using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Dtos;

public class ConnexionDto
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}