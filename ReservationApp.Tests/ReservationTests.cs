using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ReservationApp.Dtos;

namespace ReservationApp.Tests;

public class ReservationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ReservationTests(ApiFactory factory)
    {
        _factory = factory;
    }

   

    private HttpClient CreerClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> ClientAdminAsync()
    {
        var reponse = await _factory.CreateClient().PostAsJsonAsync("/api/auth/connexion",
            new ConnexionDto { Email = "admin@test.com", Password = "Admin#12345" });
        reponse.EnsureSuccessStatusCode();

        var auth = await reponse.Content.ReadFromJsonAsync<AuthReponseDto>();
        return CreerClient(auth!.Token);
    }

    private async Task<HttpClient> NouveauClientAsync()
    {
        var email = Guid.NewGuid().ToString("N") + "@test.com";
        var reponse = await _factory.CreateClient().PostAsJsonAsync("/api/auth/inscription",
            new InscriptionDto { Email = email, Password = "Client#12345" });
        reponse.EnsureSuccessStatusCode();

        var auth = await reponse.Content.ReadFromJsonAsync<AuthReponseDto>();
        return CreerClient(auth!.Token);
    }

    private async Task<RessourceDto> CreerRessourceAsync()
    {
        var admin = await ClientAdminAsync();
        var reponse = await admin.PostAsJsonAsync("/api/ressources",
            new SaisieRessourceDto { Nom = "Salle " + Guid.NewGuid().ToString("N"), Capacite = 10 });
        reponse.EnsureSuccessStatusCode();

        return (await reponse.Content.ReadFromJsonAsync<RessourceDto>())!;
    }

    private static CreerReservationDto NouvelleReservation(int ressourceId, DateTime debut, DateTime fin)
    {
        return new CreerReservationDto
        {
            RessourceId = ressourceId,
            NomClient = "Test",
            EmailClient = "test@test.com",
            Debut = debut,
            Fin = fin
        };
    }

    

    [Fact]
    public async Task Creer_une_ressource_sans_connexion_renvoie_401()
    {
        var client = _factory.CreateClient();

        var reponse = await client.PostAsJsonAsync("/api/ressources",
            new SaisieRessourceDto { Nom = "Salle X", Capacite = 5 });

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_creer_de_ressource()
    {
        var client = await NouveauClientAsync();

        var reponse = await client.PostAsJsonAsync("/api/ressources",
            new SaisieRessourceDto { Nom = "Salle Y", Capacite = 5 });

        Assert.Equal(HttpStatusCode.Forbidden, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_admin_peut_creer_une_ressource()
    {
        var admin = await ClientAdminAsync();

        var reponse = await admin.PostAsJsonAsync("/api/ressources",
            new SaisieRessourceDto { Nom = "Salle " + Guid.NewGuid().ToString("N"), Capacite = 5 });

        Assert.Equal(HttpStatusCode.Created, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_creneau_qui_chevauche_renvoie_409_et_un_creneau_voisin_est_accepte()
    {
        var ressource = await CreerRessourceAsync();
        var client = await NouveauClientAsync();
        var debut = DateTime.UtcNow.Date.AddDays(30).AddHours(10);   

        var premiere = await client.PostAsJsonAsync("/api/reservations",
            NouvelleReservation(ressource.Id, debut, debut.AddHours(2)));           
        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);

        var chevauchement = await client.PostAsJsonAsync("/api/reservations",
            NouvelleReservation(ressource.Id, debut.AddHours(1), debut.AddHours(3))); 
        Assert.Equal(HttpStatusCode.Conflict, chevauchement.StatusCode);

        var voisine = await client.PostAsJsonAsync("/api/reservations",
            NouvelleReservation(ressource.Id, debut.AddHours(2), debut.AddHours(3)));  
        Assert.Equal(HttpStatusCode.Created, voisine.StatusCode);
    }

    [Fact]
    public async Task Un_client_ne_peut_pas_annuler_la_reservation_dun_autre()
    {
        var ressource = await CreerRessourceAsync();
        var proprietaire = await NouveauClientAsync();
        var intrus = await NouveauClientAsync();
        var debut = DateTime.UtcNow.Date.AddDays(40).AddHours(10);

        var creation = await proprietaire.PostAsJsonAsync("/api/reservations",
            NouvelleReservation(ressource.Id, debut, debut.AddHours(1)));
        var reservation = await creation.Content.ReadFromJsonAsync<ReservationDto>();

        var reponse = await intrus.PostAsync("/api/reservations/" + reservation!.Id + "/annuler", null);

        Assert.Equal(HttpStatusCode.Forbidden, reponse.StatusCode);
    }
}