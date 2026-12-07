using System.Security.Claims;

namespace PersonalOdysseyAPI.Security.Models;

public class JwtModel
{
    public TimeSpan ExpireTime { get; set; }
    public required Claim[] Claims { get; set; }
}
