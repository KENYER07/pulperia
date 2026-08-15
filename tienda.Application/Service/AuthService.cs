using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using tienda.Application.DTOs.Usuario;
using tienda.Application.Interface.Repository;
using tienda.Application.Interface.Service;
using tienda.Application.Response;
using tienda.Domain.Entities;

namespace tienda.Application.Service
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _config;
        private readonly IMapper _mapper;
        private readonly IRefreshTokenRepository _refreshTokenRepository;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IConfiguration config,
            IMapper mapper,
            IRefreshTokenRepository refreshTokenRepository)
        {
            _userManager = userManager;
            _config = config;
            _mapper = mapper;
            _refreshTokenRepository = refreshTokenRepository;
        }

        #region Métodos Privados

        private UsuarioDto MapearUsuarioDto(ApplicationUser usuario)
        {
            return new UsuarioDto
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Email = usuario.Email ?? "",
                PhoneNumber = usuario.PhoneNumber ?? "",
                Rol = usuario.Rol,
                Activo = usuario.Activo
            };
        }

        private static void ValidarResultado(
            IdentityResult resultado,
            string mensajeError)
        {
            if (!resultado.Succeeded)
            {
                var errores = string.Join(
                    " | ",
                    resultado.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"{mensajeError}: {errores}");
            }
        }

        private async Task<string> GenerarTokenAsync(
            ApplicationUser usuario,
            DateTime expiracion)
        {
            var key = _config["JWT_KEY"]
                ?? throw new Exception(
                    "JWT_KEY no configurado.");

            var issuer = _config["JWT_ISSUER"]
                ?? throw new Exception(
                    "JWT_ISSUER no configurado.");

            var audience = _config["JWT_AUDIENCE"]
                ?? throw new Exception(
                    "JWT_AUDIENCE no configurado.");

            var keyBytes = Encoding.ASCII.GetBytes(key);

            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    usuario.Id),

                new Claim(
                    ClaimTypes.Name,
                    usuario.NombreCompleto),

                new Claim(
                    ClaimTypes.Email,
                    usuario.Email ?? "")
            };

            // Los permisos deben salir de ASP.NET Identity, que es la fuente
            // real usada por [Authorize(Roles = ...)]. Esto evita 403 cuando
            // ApplicationUser.Rol y AspNetUserRoles quedan desincronizados.
            var roles = await _userManager.GetRolesAsync(usuario);

            // Compatibilidad con usuarios antiguos que solo tengan guardado Rol.
            if (roles.Count == 0 && !string.IsNullOrWhiteSpace(usuario.Rol))
                roles = new List<string> { usuario.Rol.Trim() };

            foreach (var rol in roles)
                claims.Add(new Claim(ClaimTypes.Role, rol.Trim()));

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),

                Expires = expiracion,

                Issuer = issuer,

                Audience = audience,

                SigningCredentials =
                    new SigningCredentials(
                        new SymmetricSecurityKey(keyBytes),
                        SecurityAlgorithms.HmacSha256Signature)
            };

            var handler = new JwtSecurityTokenHandler();

            var token = handler.CreateToken(descriptor);

            return handler.WriteToken(token);
        }

        private static string GenerarRefreshToken()
        {
            return Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(64));
        }

        #endregion

        public async Task<RespuestaLoginDto>
            LoginAsync(UsuarioLoginDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(
                    nameof(dto),
                    "El campo es requerido.");

            var email = dto.Email
                .Trim()
                .ToLower();

            var usuario = await _userManager
                .FindByEmailAsync(email);

            if (usuario == null)
                throw new UnauthorizedAccessException(
                    "Usuario no registrado.");

            if (!usuario.Activo)
                throw new UnauthorizedAccessException(
                    "La cuenta está inactiva.");

            var passwordValido =
                await _userManager.CheckPasswordAsync(
                    usuario,
                    dto.Password);

            if (!passwordValido)
                throw new UnauthorizedAccessException(
                    "Contraseña incorrecta.");

            var expiracion =
                DateTime.UtcNow.AddMinutes(15);

            var token = await GenerarTokenAsync(
                usuario,
                expiracion);

            var refreshToken = GenerarRefreshToken();

            await _refreshTokenRepository.GuardarAsync(
                new RefreshToken
                {
                    Token = refreshToken,
                    UsuarioId = usuario.Id,
                    Expiracion = DateTime.UtcNow.AddDays(7)
                });

            return new RespuestaLoginDto
            {
                Usuario = MapearUsuarioDto(usuario),
                AccessToken = token,
                RefreshToken = refreshToken,
                ExpiraEn = expiracion
            };
        }

        public async Task<RespuestaLoginDto>
            RefreshTokenAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new ArgumentException(
                    "El refresh token es requerido.",
                    nameof(refreshToken));

            var tokenGuardado = await _refreshTokenRepository
                .ObtenerAsync(refreshToken);

            if (tokenGuardado == null ||
                tokenGuardado.Expiracion <= DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException(
                    "El refresh token es inválido o expiró.");
            }

            var usuario = tokenGuardado.Usuario;

            if (!usuario.Activo)
                throw new UnauthorizedAccessException(
                    "La cuenta está inactiva.");

            var expiracion = DateTime.UtcNow.AddMinutes(15);
            var accessToken = await GenerarTokenAsync(usuario, expiracion);
            var nuevoRefreshToken = GenerarRefreshToken();

            tokenGuardado.Token = nuevoRefreshToken;
            tokenGuardado.Expiracion = DateTime.UtcNow.AddDays(7);

            await _refreshTokenRepository
                .ActualizarAsync(tokenGuardado);

            return new RespuestaLoginDto
            {
                Usuario = MapearUsuarioDto(usuario),
                AccessToken = accessToken,
                RefreshToken = nuevoRefreshToken,
                ExpiraEn = expiracion
            };
        }

        public async Task<UsuarioDto>
            RegistrarUsuarioAsync(
                UsuarioRegistroDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(
                    nameof(dto),
                    "El campo es requerido.");

            dto.Email = dto.Email
                .Trim()
                .ToLower();

            var existeUsuario =
                await _userManager.FindByEmailAsync(
                    dto.Email);

            if (existeUsuario != null)
                throw new InvalidOperationException(
                    "El email ya está registrado.");

            var usuario =
                _mapper.Map<ApplicationUser>(dto);

            usuario.Email = dto.Email;

            usuario.UserName = dto.Email;

            usuario.EmailConfirmed = true;

            usuario.PhoneNumberConfirmed = true;
            usuario.Activo = true;

            var resultado =
                await _userManager.CreateAsync(
                    usuario,
                    dto.Password);

            ValidarResultado(
                resultado,
                "Error al registrar usuario");
            await _userManager.AddToRoleAsync(
                usuario,
                dto.Rol);

            return MapearUsuarioDto(usuario);
        }
    }
}
