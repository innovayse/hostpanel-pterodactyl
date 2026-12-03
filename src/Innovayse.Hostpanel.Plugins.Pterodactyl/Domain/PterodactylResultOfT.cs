namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The answer of a call that writes: the record the panel made or changed, or the fields it refused. The constructor
/// is private so the value and the refusal cannot disagree.
/// </summary>
/// <typeparam name="T">The record the call answers with.</typeparam>
internal sealed class PterodactylResult<T>
    where T : class
{
    /// <summary>Initializes the result.</summary>
    /// <param name="value">The record, or <see langword="null"/> for a refusal.</param>
    /// <param name="rejection">The refusal, or <see langword="null"/> for a record.</param>
    private PterodactylResult(T? value, PterodactylRejection? rejection)
    {
        Value = value;
        Rejection = rejection;
    }

    /// <summary>Gets the record, or <see langword="null"/> when the panel refused.</summary>
    public T? Value { get; }

    /// <summary>Gets the refusal, or <see langword="null"/> when the panel accepted.</summary>
    public PterodactylRejection? Rejection { get; }

    /// <summary>Builds an accepted result.</summary>
    /// <param name="value">The record.</param>
    /// <returns>The result.</returns>
    public static PterodactylResult<T> Ok(T value)
    {
        return new PterodactylResult<T>(value, null);
    }

    /// <summary>Builds a refused result.</summary>
    /// <param name="rejection">The refused fields.</param>
    /// <returns>The result.</returns>
    public static PterodactylResult<T> Refuse(PterodactylRejection rejection)
    {
        return new PterodactylResult<T>(null, rejection);
    }
}
