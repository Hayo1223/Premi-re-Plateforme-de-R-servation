using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Dtos;

public class CreerReservationDto
{
    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant de la ressource est invalide.")]
    public int RessourceId { get; set; }

    [Required(ErrorMessage = "Le nom du client est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string NomClient { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'email n'est pas valide.")]
    [StringLength(254, ErrorMessage = "L'email est trop long.")]
    public string EmailClient { get; set; } = string.Empty;

    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
}