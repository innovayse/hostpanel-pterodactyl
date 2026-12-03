using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;

/// <summary>
/// The Application API routes the plugin calls (<c>routes/api-application.php</c> of the panel) and the names its log
/// lines and failures give them. A name never carries a value, so a log line cannot leak an e-mail address.
/// </summary>
internal static class PterodactylPaths
{
    /// <summary>The root of the Application API.</summary>
    public const string Root = "/api/application/";

    /// <summary>The name of the server look up by external id.</summary>
    public const string FindServerByExternalId = "find-server-by-external-id";

    /// <summary>The name of the server read.</summary>
    public const string FindServer = "find-server";

    /// <summary>The name of the server count.</summary>
    public const string CountServers = "count-servers";

    /// <summary>The name of the user look up by external id.</summary>
    public const string FindUserByExternalId = "find-user-by-external-id";

    /// <summary>The name of the user look up by e-mail address.</summary>
    public const string FindUserByEmail = "find-user-by-email";

    /// <summary>The name of the user create.</summary>
    public const string CreateUser = "create-user";

    /// <summary>The name of the egg read.</summary>
    public const string FindEgg = "find-egg";

    /// <summary>The name of the server create.</summary>
    public const string CreateServer = "create-server";

    /// <summary>The name of the build change.</summary>
    public const string UpdateBuild = "update-build";

    /// <summary>The name of the suspension.</summary>
    public const string Suspend = "suspend-server";

    /// <summary>The name of the unsuspension.</summary>
    public const string Unsuspend = "unsuspend-server";

    /// <summary>The name of the reinstall.</summary>
    public const string Reinstall = "reinstall-server";

    /// <summary>The name of the server delete.</summary>
    public const string DeleteServer = "delete-server";

    /// <summary>The collection of servers: <c>servers</c>.</summary>
    public const string Servers = "servers";

    /// <summary>The collection of users: <c>users</c>.</summary>
    public const string Users = "users";

    /// <summary>The build action of a server: <c>PATCH servers/{id}/build</c>.</summary>
    public const string BuildAction = "build";

    /// <summary>The suspend action of a server: <c>POST servers/{id}/suspend</c>.</summary>
    public const string SuspendAction = "suspend";

    /// <summary>The unsuspend action of a server: <c>POST servers/{id}/unsuspend</c>.</summary>
    public const string UnsuspendAction = "unsuspend";

    /// <summary>The reinstall action of a server: <c>POST servers/{id}/reinstall</c>, answered 204 by <c>ServerManagementController::reinstall</c>.</summary>
    public const string ReinstallAction = "reinstall";

    /// <summary>The server list, one per page, read for its total.</summary>
    public const string ServerCount = "servers?per_page=1";

    /// <summary>The path of a server look up by external id.</summary>
    /// <param name="externalId">The external id.</param>
    /// <returns>The relative path, escaped.</returns>
    public static string ServerByExternalId(string externalId)
    {
        return "servers/external/" + Uri.EscapeDataString(externalId);
    }

    /// <summary>The path of a server, or of an action on it.</summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="action">The action, such as <c>suspend</c>, or <see langword="null"/> for the server itself.</param>
    /// <returns>The relative path.</returns>
    public static string Server(int serverId, string? action = null)
    {
        var path = "servers/" + serverId.ToString(CultureInfo.InvariantCulture);
        return action is null ? path : path + "/" + action;
    }

    /// <summary>The path of a user look up by external id.</summary>
    /// <param name="externalId">The external id.</param>
    /// <returns>The relative path, escaped.</returns>
    public static string UserByExternalId(string externalId)
    {
        return "users/external/" + Uri.EscapeDataString(externalId);
    }

    /// <summary>How many users one page of the e-mail look up asks for; the panel's own maximum is 100.</summary>
    public const int UsersPerPage = 100;

    /// <summary>The path of one page of the user list filtered by e-mail address.</summary>
    /// <param name="email">The e-mail address.</param>
    /// <param name="page">The page, counted from 1.</param>
    /// <returns>The relative path with its query, escaped.</returns>
    public static string UsersByEmail(string email, int page)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"users?filter%5Bemail%5D={Uri.EscapeDataString(email)}&per_page={UsersPerPage}&page={page}");
    }

    /// <summary>The path of an egg with its variables.</summary>
    /// <param name="nestId">The nest.</param>
    /// <param name="eggId">The egg.</param>
    /// <returns>The relative path with its query.</returns>
    public static string Egg(int nestId, int eggId)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"nests/{nestId}/eggs/{eggId}?include=variables");
    }
}
