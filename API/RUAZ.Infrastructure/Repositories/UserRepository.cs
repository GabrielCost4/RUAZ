using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RUAZ.Application.Interfaces;
using RUAZ.Domain.Entities;
using RUAZ.Infrastructure.Data;

namespace RUAZ.Infrastructure.Repositories
{
    public class UserRepository(
        AppDbContext _context
    ) : IUserRepository
    {
        public async Task<User?> GetByEmail(string email)
        {
            return await _context.Users
            .FirstOrDefaultAsync(e => e.Email == email);
        }

        public async Task<User?> GetById(Guid id)
        {
            return await _context.Users
            .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }
    }
}