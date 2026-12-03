using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TAD.API.Models;

namespace TAD.API.Services
{
    // ADDED/REPLACES: the .NET Framework version used OWIN's
    // OAuthAuthorizationServerProvider to validate credentials and issue a
    // bearer token automatically at POST /token. ASP.NET Core has no OWIN
    // pipeline and no built-in token endpoint, so this service creates the
    // JWT by hand, and Controllers/AccountController.cs exposes it at
    // POST /api/account/login. The claims placed on the token (Name, Role,
    // UsrId) are identical to the Framework version, so every
    // [Authorize(Roles = "...")] attribute and BaseApiController.CurrentUserId
    // continues to work exactly as before.
    public class TokenService
    {
        private readonly IConfiguration _config;

        public TokenService(IConfiguration config)
        {
            _config = config;
        }

        public string CreateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.PermissionLevel),
                new Claim("UsrId", user.UsrId.ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiryHours = double.Parse(_config["Jwt:ExpiryHours"] ?? "8");

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(expiryHours),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
