namespace GenieSoft.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hacher(string motDePasseClair);
    bool Verifier(string motDePasseClair, string hash);
}
