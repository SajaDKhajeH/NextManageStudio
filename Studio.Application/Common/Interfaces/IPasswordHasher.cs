namespace Studio.Application.Common.Interfaces;

public enum PasswordVerificationOutcome
{
    Failed = 0,
    Success,

    /// <summary>Password is correct but the stored value is legacy/weak and must be re-hashed and persisted.</summary>
    SuccessRehashNeeded
}

/// <summary>One-way password hashing port. Handlers never compare or store raw passwords.</summary>
public interface IPasswordHasher
{
    /// <summary>Returns a salted, self-describing hash suitable for storage.</summary>
    string Hash(string password);

    /// <summary>
    /// Verifies <paramref name="providedPassword"/> against <paramref name="storedHash"/>.
    /// A <c>null</c>/empty <paramref name="storedHash"/> (e.g. unknown user) performs equivalent work and returns
    /// <see cref="PasswordVerificationOutcome.Failed"/>, so callers do not leak user existence through timing.
    /// </summary>
    PasswordVerificationOutcome Verify(string storedHash, string providedPassword);
}
