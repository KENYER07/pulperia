using Microsoft.EntityFrameworkCore;
using tienda.Application.Interface.Repository;
using tienda.Domain.Entities;
using tienda.Infrastructure.Data;

namespace tienda.Infrastructure.Repositories
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly ApplicationDbContex _context;

        public RefreshTokenRepository(ApplicationDbContex context)
        {
            _context = context;
        }

        public async Task GuardarAsync(RefreshToken refreshToken)
        {
            await _context.RefreshTokens.AddAsync(refreshToken);
            await _context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> ObtenerAsync(string token)
        {
            return await _context.RefreshTokens
                .Include(x => x.Usuario)
                .FirstOrDefaultAsync(x => x.Token == token);
        }

        public async Task ActualizarAsync(RefreshToken refreshToken)
        {
            _context.RefreshTokens.Update(refreshToken);
            await _context.SaveChangesAsync();
        }
    }
}
