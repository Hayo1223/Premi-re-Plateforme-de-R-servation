using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Dtos;

public class CreerReservationDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Le créneau est invalide.")]
    public int CreneauId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string NomClient { get; set; } = string.Empty;
}