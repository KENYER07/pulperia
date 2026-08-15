using AutoMapper;
using Microsoft.AspNetCore.Identity;
using tienda.Application.DTOs.Usuario;
using tienda.Application.Interface.Repository;
using tienda.Application.Interface.Service;

namespace tienda.Application.Service
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IUsuarioRepository _repository;
        private readonly IMapper _mapper;
        private readonly UserManager<tienda.Domain.Entities.ApplicationUser>
            _userManager;

        public UsuarioService(
            IUsuarioRepository repository,
            IMapper mapper,
            UserManager<tienda.Domain.Entities.ApplicationUser> userManager)
        {
            _repository = repository;
            _mapper = mapper;
            _userManager = userManager;
        }

        private static void ValidarRol(string rol)
        {
            if (rol != "Admin" && rol != "Vendedor")
                throw new ArgumentException(
                    "El rol debe ser Admin o Vendedor.");
        }

        private static void ValidarResultado(
            IdentityResult resultado,
            string mensaje)
        {
            if (resultado.Succeeded)
                return;

            var errores = string.Join(
                " | ",
                resultado.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"{mensaje}: {errores}");
        }

        public async Task<int> ContarAsync()
        {
            return await _repository.ContarAsync();
        }

        public async Task<UsuarioDto?> ObtenerPorIdAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException(
                    "El ID es requerido.");

            var registro = await _repository
                .ObtenerPorIdAsync(id);

            if (registro == null)
                throw new KeyNotFoundException(
                    "Usuario no encontrado.");

            return _mapper.Map<UsuarioDto>(registro);
        }

        public async Task<IEnumerable<UsuarioDto>>
            ObtenerTodosAsync(int pagina, int tamano)
        {
            var registros = await _repository
                .ObtenerTodosAsync(pagina, tamano);

            return _mapper
                .Map<IEnumerable<UsuarioDto>>(registros);
        }

        public async Task<UsuarioDto> CrearAsync(
            UsuarioCrearDto dto)
        {
            ValidarRol(dto.Rol);

            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _userManager.FindByEmailAsync(email) != null)
                throw new InvalidOperationException(
                    "El correo ya está registrado.");

            var usuario =
                new tienda.Domain.Entities.ApplicationUser
                {
                    NombreCompleto = dto.NombreCompleto.Trim(),
                    Email = email,
                    UserName = email,
                    PhoneNumber = dto.PhoneNumber.Trim(),
                    Rol = dto.Rol,
                    Activo = true,
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = true
                };

            var resultado = await _userManager.CreateAsync(
                usuario,
                dto.Password);

            ValidarResultado(
                resultado,
                "No se pudo crear el usuario");

            var resultadoRol = await _userManager.AddToRoleAsync(
                usuario,
                dto.Rol);

            if (!resultadoRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);
                ValidarResultado(
                    resultadoRol,
                    "No se pudo asignar el rol");
            }

            return _mapper.Map<UsuarioDto>(usuario);
        }

        public async Task<UsuarioDto> ActualizarAsync(
            string id,
            UsuarioEditarDto dto)
        {
            ValidarRol(dto.Rol);

            var usuario = await _userManager.FindByIdAsync(id)
                ?? throw new KeyNotFoundException(
                    "Usuario no encontrado.");

            var email = dto.Email.Trim().ToLowerInvariant();
            var usuarioConEmail = await _userManager
                .FindByEmailAsync(email);

            if (usuarioConEmail != null &&
                usuarioConEmail.Id != usuario.Id)
            {
                throw new InvalidOperationException(
                    "El correo ya pertenece a otro usuario.");
            }

            usuario.NombreCompleto = dto.NombreCompleto.Trim();
            usuario.Email = email;
            usuario.UserName = email;
            usuario.PhoneNumber = dto.PhoneNumber.Trim();
            usuario.Rol = dto.Rol;
            usuario.Activo = dto.Activo;

            ValidarResultado(
                await _userManager.UpdateAsync(usuario),
                "No se pudo actualizar el usuario");

            var rolesActuales = await _userManager
                .GetRolesAsync(usuario);

            if (rolesActuales.Any())
            {
                ValidarResultado(
                    await _userManager.RemoveFromRolesAsync(
                        usuario,
                        rolesActuales),
                    "No se pudo actualizar el rol");
            }

            ValidarResultado(
                await _userManager.AddToRoleAsync(
                    usuario,
                    dto.Rol),
                "No se pudo asignar el rol");

            if (!string.IsNullOrWhiteSpace(dto.Password))
            {
                var token = await _userManager
                    .GeneratePasswordResetTokenAsync(usuario);

                ValidarResultado(
                    await _userManager.ResetPasswordAsync(
                        usuario,
                        token,
                        dto.Password),
                    "No se pudo actualizar la contraseña");
            }

            return _mapper.Map<UsuarioDto>(usuario);
        }

        public async Task EliminarAsync(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id)
                ?? throw new KeyNotFoundException(
                    "Usuario no encontrado.");

            usuario.Activo = false;

            ValidarResultado(
                await _userManager.UpdateAsync(usuario),
                "No se pudo desactivar el usuario");
        }
    }
}
