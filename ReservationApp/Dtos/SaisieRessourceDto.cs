using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Dtos;

public class SaisieRessourceDto
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères.")]
    public string? Description { get; set; }

    [Range(1, 1000, ErrorMessage = "La capacité doit être comprise entre 1 et 1000.")]
    public int Capacite { get; set; }
}