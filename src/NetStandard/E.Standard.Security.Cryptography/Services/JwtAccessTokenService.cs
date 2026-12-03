using System;
using System.Collections.Generic;
using System.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using E.Standard.Extensions.Text;
using E.Standard.Security.Cryptography.Abstractions;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace E.Standard.Security.Cryptography.Services;

public class JwtAccessTokenService
{
    private const string DefaultIssuer = "webgis";
    private SymmetricSecurityKey _key;
    private TokenValidationParameters _validationParameters;

    private readonly IRotatingKeyRing _keyRing;
    private readonly byte[] _hkdfSalt;
    private RotatingSigningKeys _rotatingKeys;

    private JwtAccessTokenService() { }
    public JwtAccessTokenService(IOptions<CryptoServiceOptions> options, IRotatingKeyRing keyRing = null)
    {
        var cryptoOptions = options.Value;

        _keyRing = keyRing;
        _hkdfSalt = cryptoOptions.HashBytesSalt;
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cryptoOptions.DefaultPassword));
        _validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = DefaultIssuer,

            ValidateAudience = false,
            //ValidAudience = audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            ValidateIssuerSigningKey = true,
            IssuerSigningKeyResolver = (token, securityToken, kid, parameters) => SigningKeys(),
        };
    }

    public const string PortalLoginAudience = "webgis-portal-login";

    // [0] signs new tokens, all are accepted for validation (see RotatingKeySet)
    private IReadOnlyList<SecurityKey> SigningKeys()
    {
        var keySet = _keyRing?.Current;
        if (keySet is null || keySet.Keys.Count == 0)
        {
            return [_key];
        }

        var rotatingKeys = _rotatingKeys;
        if (!ReferenceEquals(rotatingKeys?.KeySet, keySet))
        {
            rotatingKeys = _rotatingKeys = new RotatingSigningKeys(
                keySet,
                keySet.Candidates<SecurityKey>(_key, ikm => new SymmetricSecurityKey(
                    HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, _hkdfSalt, Encoding.UTF8.GetBytes("webgis-jwt")))));
        }

        return rotatingKeys.Keys;
    }

    private record RotatingSigningKeys(RotatingKeySet KeySet, IReadOnlyList<SecurityKey> Keys);

    public string GenerateToken(string userName, int lifeTimeMinutes, string audience = null)
    {
        var credentials = new SigningCredentials(SigningKeys()[0], SecurityAlgorithms.HmacSha256);

        List<Claim> claims = new List<Claim>()
        {
            new Claim(ClaimTypes.Name, userName)
        };

        var tokenDescriptor = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(lifeTimeMinutes),
            SigningCredentials = credentials,
            Issuer = DefaultIssuer,
            Audience = String.IsNullOrEmpty(audience) ? null : audience,
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var securityToken = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(securityToken);
    }

    public ClaimsPrincipal ValidateToken(string token, string requiredAudience = null)
    {
        var tokenHandler = new JwtSecurityTokenHandler();

        try
        {
            var principal = tokenHandler.ValidateToken(
                                token,
                                _validationParameters,
                                out SecurityToken validatedToken
                            );

            if (validatedToken is JwtSecurityToken jwtToken)
            {
                if (!jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
                {
                    throw new SecurityTokenException("Invalid token algorithm");
                }

                if (!String.IsNullOrEmpty(requiredAudience)
                    && !jwtToken.Audiences.Contains(requiredAudience))
                {
                    throw new SecurityTokenException("Invalid token audience");
                }
            }
            else if (!String.IsNullOrEmpty(requiredAudience))
            {
                throw new SecurityTokenException("Invalid token audience");
            }

            return principal;
        }
        catch (Exception ex)
        {
            throw new SecurityTokenException("Token validation failed", ex);
        }
    }

    public string ValidatedName(string token, string requiredAudience = null)
        => ValidateToken(token, requiredAudience).Identity.Name;

    static public JwtAccessTokenService Create(string signingPassword)
    {
        var symKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(signingPassword.DoubleToMinLength(32)));

        return new JwtAccessTokenService()
        {
            _key = symKey,
            _validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = DefaultIssuer,

                ValidateAudience = false,
                //ValidAudience = audience,

                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = symKey,
            }
        };
    }
}
