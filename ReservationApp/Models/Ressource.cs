namespace ReservationApp.Models;
    public class Ressource
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Capacite { get; set; }
        public List<Reservation> Reservation {get; set; } = [];
    }
