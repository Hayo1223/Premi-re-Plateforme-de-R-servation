namespace ReservationApp.Models;

public class Creneau
{
    public int Id { get; set; }

    public int RessourceId { get; set; }
    public Ressource? Ressource { get; set; }

    public DateTime Debut { get; set; }
    public DateTime Fin { get; set; }

    public List<Reservation> Reservations { get; set; } = new List<Reservation>();
}