using Mayday.Data;
using Mayday.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Mayday.Services;

public class AdminUserService(
    AppDbContext db,
    KanbanService kanbanService,
    AccountPasswordService passwordService,
    EmailService emailService,
    NavigationManager navigation)
{
    public async Task<List<EmployeeAdminRow>> GetEmployeesAsync()
    {
        return await db.Employees
            .OrderByDescending(x => x.IsAdmin)
            .ThenBy(x => x.DisplayName)
            .Select(x => new EmployeeAdminRow
            {
                Id = x.Id,
                Login = x.Login,
                DisplayName = x.DisplayName,
                IsAdmin = x.IsAdmin,
                OpenOwnedTicketsCount = x.OwnedTickets.Count(ticket => ticket.IsOpen),
                OwnedTicketsCount = x.OwnedTickets.Count
            })
            .ToListAsync();
    }

    public async Task<List<CustomerAdminRow>> GetCustomersAsync()
    {
        return await db.Customers
            .OrderBy(x => x.PhoneNumber)
            .Select(x => new CustomerAdminRow
            {
                Id = x.Id,
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                OpenTicketsCount = x.Tickets.Count(ticket => ticket.IsOpen),
                TicketsCount = x.Tickets.Count
            })
            .ToListAsync();
    }

    public async Task<string> CreateEmployeeAsync(CreateEmployeeAdminModel model)
    {
        var login = model.Login.Trim();
        var displayName = model.DisplayName.Trim();
        if (string.IsNullOrWhiteSpace(login))
        {
            throw new InvalidOperationException("Podaj login użytkownika.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new InvalidOperationException("Podaj nazwę użytkownika.");
        }

        var loginExists = await db.Employees.AnyAsync(x => x.Login.ToLower() == login.ToLower());
        if (loginExists)
        {
            throw new InvalidOperationException("Użytkownik o takim loginie już istnieje.");
        }

        var generatedPassword = string.IsNullOrWhiteSpace(model.Password)
            ? passwordService.GenerateEmployeePassword()
            : model.Password.Trim();

        var employee = new Employee
        {
            Login = login,
            DisplayName = displayName,
            IsAdmin = model.IsAdmin,
            Password = passwordService.Hash(generatedPassword)
        };

        try
        {
            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            await kanbanService.CreateEmployeeBoardAsync(employee.DisplayName, employee.Id);
            return generatedPassword;
        }
        catch (DbUpdateException)
        {
            DetachChangedEntries();
            throw new InvalidOperationException("Nie udało się dodać użytkownika. Sprawdź, czy login nie jest już zajęty.");
        }
    }

    public async Task<string> CreateCustomerAsync(CreateCustomerAdminModel model)
    {
        var phoneNumber = PhoneNumberHelper.Compose(model.PhonePrefix, model.PhoneNumber);

        var customerExists = await db.Customers.AnyAsync(x => x.PhoneNumber == phoneNumber);
        if (customerExists)
        {
            throw new InvalidOperationException("Klient o takim numerze telefonu już istnieje.");
        }

        var generatedPassword = string.IsNullOrWhiteSpace(model.Password)
            ? passwordService.GenerateCustomerPassword()
            : model.Password.Trim();

        var customer = new Customer
        {
            PhoneNumber = phoneNumber,
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            PortalPassword = passwordService.Hash(generatedPassword)
        };

        try
        {
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            return generatedPassword;
        }
        catch (DbUpdateException)
        {
            DetachChangedEntries();
            throw new InvalidOperationException("Nie udało się dodać klienta. Sprawdź, czy numer telefonu nie jest już zajęty.");
        }
    }

    public async Task<string> ResetEmployeePasswordAsync(int employeeId)
    {
        var employee = await db.Employees.FirstAsync(x => x.Id == employeeId);
        var generatedPassword = passwordService.GenerateEmployeePassword();
        employee.Password = passwordService.Hash(generatedPassword);
        await db.SaveChangesAsync();
        return generatedPassword;
    }

    public async Task<CustomerPasswordResetResult> ResetCustomerPasswordAsync(int customerId)
    {
        var customer = await db.Customers.FirstAsync(x => x.Id == customerId);
        var generatedPassword = passwordService.GenerateCustomerPassword();
        customer.PortalPassword = passwordService.Hash(generatedPassword);
        await db.SaveChangesAsync();

        var emailResult = string.IsNullOrWhiteSpace(customer.Email)
            ? EmailSendResult.Skipped("Klient nie ma ustawionego adresu email.")
            : await emailService.SendAsync(BuildCustomerPasswordResetEmail(customer, generatedPassword));

        var message = emailResult.Sent
            ? "Zresetowano hasło klienta i wysłano nowe hasło e-mailem."
            : $"Zresetowano hasło klienta, ale e-mail nie został wysłany. {emailResult.Message}";

        return new CustomerPasswordResetResult(generatedPassword, emailResult, message);
    }

    public async Task DeleteEmployeeAsync(int employeeId, int? currentEmployeeId)
    {
        if (currentEmployeeId == employeeId)
        {
            throw new InvalidOperationException("Nie możesz usunąć aktualnie zalogowanego użytkownika.");
        }

        var employee = await db.Employees
            .Include(x => x.OwnedTickets)
            .FirstAsync(x => x.Id == employeeId);

        var employeeBoard = await kanbanService.GetEmployeeBoardByEmployeeIdAsync(employeeId);
        if (employeeBoard is not null)
        {
            var cardsCount = await kanbanService.GetBoardCardsCountAsync(employeeBoard.Id);
            if (cardsCount > 0)
            {
                throw new InvalidOperationException("Nie można usunąć pracownika, ponieważ jego tablica Kanban zawiera karty.");
            }
        }

        foreach (var ticket in employee.OwnedTickets)
        {
            ticket.OwnerEmployeeId = null;
        }

        db.Employees.Remove(employee);
        await db.SaveChangesAsync();

        if (employeeBoard is not null)
        {
            await kanbanService.DeleteBoardIfEmptyAsync(employeeBoard.Id);
        }
    }

    public async Task DeleteCustomerAsync(int customerId)
    {
        var customer = await db.Customers
            .Include(x => x.Tickets)
            .FirstAsync(x => x.Id == customerId);

        if (customer.Tickets.Count > 0)
        {
            throw new InvalidOperationException("Nie można usunąć klienta, który ma przypisane zgłoszenia.");
        }

        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
    }

    private void DetachChangedEntries()
    {
        foreach (var entry in db.ChangeTracker.Entries().Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            entry.State = EntityState.Detached;
        }
    }

    private EmailSendRequest BuildCustomerPasswordResetEmail(Customer customer, string password)
    {
        var portalUrl = navigation.ToAbsoluteUri("/login-client").ToString();
        var subject = "Nowe hasło do panelu klienta Mayday";
        var textBody = $"""
            Dzień dobry,

            hasło do panelu klienta zostało zresetowane.

            Panel klienta: {portalUrl}
            Login: {customer.PhoneNumber}
            Nowe hasło: {password}
            """;

        var htmlBody = $"""
            <h2>Nowe hasło do panelu klienta</h2>
            <p>Hasło do panelu klienta zostało zresetowane.</p>
            <p><strong>Panel klienta:</strong> <a href="{WebUtility.HtmlEncode(portalUrl)}">{WebUtility.HtmlEncode(portalUrl)}</a></p>
            <p><strong>Login:</strong> {WebUtility.HtmlEncode(customer.PhoneNumber)}<br><strong>Nowe hasło:</strong> {WebUtility.HtmlEncode(password)}</p>
            """;

        return new EmailSendRequest(customer.Email!, customer.PhoneNumber, subject, htmlBody, textBody);
    }
}
