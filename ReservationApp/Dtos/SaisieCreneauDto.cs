using System.ComponentModel.DataAnnotations;

namespace ReservationApp.Dtos;

public class SaisieCreneauDto
{
    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant de la ressource est invalide.")]
    public int RessourceId { get; set; }

    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
}