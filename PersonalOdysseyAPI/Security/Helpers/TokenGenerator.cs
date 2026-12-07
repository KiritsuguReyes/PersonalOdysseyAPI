using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using PersonalOdysseyAPI.Security.Environments;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Security.Helpers;

public class TokenGenerator
{
    public string Generate(JwtModel data)
    {
        if (data.Claims.Length == 0)
            throw new ArgumentException("Arguments to create token are not valid.");

        var credentials = new SigningCredentials(
            key: new SymmetricSecurityKey(Encoding.UTF8.GetBytes(AuthConfigEnv.SecretKey)),
            algorithm: SecurityAlgorithms.HmacSha256Signature
        );

        var tokenConfig = new JwtSecurityToken(
            issuer: AuthConfigEnv.Issuer,
            audience: AuthConfigEnv.Audience,
            claims: data.Claims,
            expires: DateTime.UtcNow + data.ExpireTime,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(tokenConfig);
    }
}
