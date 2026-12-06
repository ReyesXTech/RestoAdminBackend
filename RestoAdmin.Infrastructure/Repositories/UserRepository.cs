using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;

namespace RestoAdmin.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<List<User>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);
    }

    public async Task<User?> GetByCredentialsAsync(string fullName, CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.FullName == fullName && u.IsActive, ct);
    }

    public async Task<User?> GetByCredentialsAsync(string fullName, Guid tenantId, CancellationToken ct = default)
    {
        // IgnoreQueryFilters a propósito: el login ocurre ANTES de saber el tenant.
        // El filtro por tenant lo ponemos aquí a mano, explícito, para que se lea
        // que no nos estamos saltando el aislamiento: lo estamos aplicando a mano.
        return await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.FullName == fullName && u.IsActive, ct);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        // IgnoreQueryFilters a propósito: el login ocurre antes de saber el tenant.
        // El email es único global, así que no hay ambigüedad posible.
        var normalized = Domain.Entities.User.NormalizeEmail(email);

        return await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalized, ct);
    }

    public async Task<User?> GetByIdGlobalAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<Guid> CreateAsync(User user, CancellationToken ct = default)
    {
        await _context.Users.AddAsync(user, ct);
        await _context.SaveChangesAsync(ct);
        return user.Id;
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        // Se busca con una consulta filtrada (no FindAsync): FindAsync va por PK y
        // no queremos que un id de otro restaurante pueda llegar a borrarse.
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user != null)
        {
            _context.Users.Remove(user);
            await _context.SaveChangesAsync(ct);
        }
    }
}
