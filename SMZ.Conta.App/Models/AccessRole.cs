namespace SMZ.Conta.App.Models;

public enum AccessRole
{
    Base,
    Administrator,
    Advanced,
}

public static class AccessRoleExtensions
{
    public static string ToDatabaseValue(this AccessRole role) => role switch
    {
        AccessRole.Base => "Base",
        AccessRole.Advanced => "Avanzato",
        AccessRole.Administrator => "Amministratore",
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    public static string ToDisplayName(this AccessRole role) => role switch
    {
        AccessRole.Base => "Utente base",
        AccessRole.Advanced => "Utente avanzato",
        AccessRole.Administrator => "Admin",
        _ => role.ToString(),
    };

    public static AccessRole ParseDatabaseValue(string value) => value switch
    {
        "Base" => AccessRole.Base,
        "Avanzato" => AccessRole.Advanced,
        "Amministratore" => AccessRole.Administrator,
        _ => throw new InvalidOperationException($"Ruolo di accesso non riconosciuto: {value}"),
    };
}
