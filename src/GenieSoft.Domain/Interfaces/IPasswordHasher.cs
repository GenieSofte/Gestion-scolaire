namespace GenieSoft.Domain.Interfaces;

public interface IPasswordHasher
{
    string Hacher(string motDePasseClair);
    bool Verifier(string motDePasseClair, string hash);
}
