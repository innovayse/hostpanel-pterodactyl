using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

/// <summary>One request to the Application API.</summary>
/// <param name="Operation">The name of the call for logs and failures (<c>PterodactylPaths</c>); never carries a value.</param>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The path below <c>/api/application/</c>, with its query, already escaped.</param>
/// <param name="Body">The JSON body, or <see langword="null"/> for none. It can hold a password: never log it.</param>
internal sealed record PterodactylCall(string Operation, HttpMethod Method, string Path, JsonObject? Body)
{
    /// <summary>Writes the call without its path and body, which can carry an e-mail address or a password.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"PterodactylCall {{ Operation = {Operation}, Method = {Method} }}";
    }
}
