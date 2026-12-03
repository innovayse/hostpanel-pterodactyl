using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>A server the fake panel holds.</summary>
internal sealed class FakeServer
{
    /// <summary>Gets or sets the internal id.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the external id, or <see langword="null"/>.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Gets or sets the status; <see langword="null"/> for installed and not suspended.</summary>
    public string? Status { get; set; }

    /// <summary>Gets or sets the owner's user id.</summary>
    public int UserId { get; set; }

    /// <summary>Gets or sets the egg id.</summary>
    public int EggId { get; set; }

    /// <summary>Gets or sets the primary allocation id.</summary>
    public int AllocationId { get; set; }

    /// <summary>Gets or sets the display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the last <c>limits</c> object the panel stored.</summary>
    public JsonObject Limits { get; set; } = new JsonObject();

    /// <summary>Gets or sets the last <c>feature_limits</c> object the panel stored.</summary>
    public JsonObject FeatureLimits { get; set; } = new JsonObject();

    /// <summary>Gets or sets the environment the server was created with.</summary>
    public JsonObject Environment { get; set; } = new JsonObject();
}
