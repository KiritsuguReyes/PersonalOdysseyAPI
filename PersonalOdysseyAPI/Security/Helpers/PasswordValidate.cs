using BCrypt.Net;

namespace PersonalOdysseyAPI.Security.Helpers;

/// <summary>
/// Hash de contraseñas con BCrypt. La sal va incluida en cada hash, así que no hay una clave que configurar.
/// </summary>
public class PasswordValidate
{
    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool IsValid(string password, string passwordDb)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordDb))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordDb);
        }
        catch (SaltParseException)
        {
            // El valor guardado no es un hash BCrypt (por ejemplo, una contraseña en texto plano)
            return false;
        }
    }
}
