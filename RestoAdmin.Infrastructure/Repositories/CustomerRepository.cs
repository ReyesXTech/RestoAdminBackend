using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence;
using System.Text.RegularExpressions;

namespace RestoAdmin.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly ApplicationDbContext _context;

    public CustomerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<Customer?> GetByPhoneAsync(string phoneValue, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(phoneValue))
            return null;

        // Normalizar: eliminar espacios, guiones, puntos y paréntesis
        var cleaned = Regex.Replace(phoneValue, @"[\s\-\.\(\)]", "");

        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Phone.Value == cleaned, ct);
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        await _context.Customers.AddAsync(customer, ct);
        await _context.SaveChangesAsync(ct);
        return customer.Id;
    }

    public async Task UpdateAsync(Customer customer, CancellationToken ct = default)
    {
        _context.Customers.Update(customer);
        await _context.SaveChangesAsync(ct);
    }
}