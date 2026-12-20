namespace ReservationApp.Models;

public class Reservation
{
    public int Id { get; set; }
    public int RessourceId { get; set; }
    public Ressource? Ressource { get; set; }
    public string NomClient { get; set; } = string.Empty;
    public string EmailClient { get; set; } = string.Empty;
    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }
    public StatutReservation Statut { get; set; }
    public string? UtilisateurId { get; set; }
}