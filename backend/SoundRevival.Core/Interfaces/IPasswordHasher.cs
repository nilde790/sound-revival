namespace SoundRevival.Core.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string password);

    bool VerifyPassword(string password, string passwordHash);

    /// <summary>
    /// Spends the same time as <see cref="VerifyPassword"/> without a stored hash.
    /// Login calls it when the email is unknown, so response time does not reveal
    /// which emails are registered (SEC-6). Never throws for any password.
    /// </summary>
    void VerifyAgainstDummyHash(string password);
}
