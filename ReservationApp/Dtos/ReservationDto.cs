namespace ReservationApp.Dtos;

public class ReservationDto
{
    public int Id { get; set; }
    public int CreneauId { get; set; }
    public int RessourceId { get; set; }
    public string NomRessource { get; set; } = string.Empty;
    public string NomClient { get; set; } = string.Empty;
    public string EmailClient { get; set; } = string.Empty;
    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
    public string Statut { get; set; } = string.Empty;
}