namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The panel refused a request with HTTP 422: the request fields its validation named. Only the field names are kept
/// (the panel's <c>meta.source_field</c>); the panel's sentences are not, since they can repeat a submitted value.
/// </summary>
/// <param name="Fields">The names of the refused fields, such as <c>username</c> or <c>environment.SERVER_JARFILE</c>.</param>
internal sealed record PterodactylRejection(IReadOnlyList<string> Fields)
{
    /// <summary>Tells whether the panel refused a field or anything below it.</summary>
    /// <param name="field">The field name, such as <c>limits</c> for every limit.</param>
    /// <returns><see langword="true"/> when a refused field is that field or lies below it.</returns>
    public bool Touches(string field)
    {
        return Fields.Any(f => f == field || f.StartsWith(field + ".", StringComparison.Ordinal));
    }
}
