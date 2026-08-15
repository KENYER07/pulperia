using tienda.Application.DTOs.Usuario;
using tienda.Application.Response;

namespace tienda.Application.Interface.Service
{
    public interface IAuthService
    {
        Task<RespuestaLoginDto>
            LoginAsync(UsuarioLoginDto dto);

        Task<RespuestaLoginDto>
            RefreshTokenAsync(string refreshToken);

        Task<UsuarioDto>
            RegistrarUsuarioAsync(UsuarioRegistroDto dto);
    }
}
