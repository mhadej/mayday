using Mayday.Data;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class AccountPasswordMigrationService(AppDbContext db, AccountPasswordService passwordService)
{
    public async Task HashLegacyPasswordsAsync()
    {
        var changed = false;

        foreach (var employee in await db.Employees.ToListAsync())
        {
            if (!passwordService.IsHash(employee.Password))
            {
                employee.Password = passwordService.Hash(employee.Password);
                changed = true;
            }
        }

        foreach (var customer in await db.Customers.ToListAsync())
        {
            if (!passwordService.IsHash(customer.PortalPassword))
            {
                customer.PortalPassword = passwordService.Hash(customer.PortalPassword);
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("VACUUM;");
        }
    }
}
