namespace HotelReservation.Services.Interfaces;

public interface IHachageMotDePasse
{
    string Hacher(string motDePasse);
    bool Verifier(string motDePasse, string hash);
}
