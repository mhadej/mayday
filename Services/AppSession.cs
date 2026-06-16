using Mayday.Data;
using Mayday.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace Mayday.Services;

public class AppSession(ProtectedLocalStorage localStorage, AppDbContext db, AccountPasswordService passwordService)
{
    private const string StorageKey = "mayday.session";
    private static readonly TimeSpan SessionDuration = TimeSpan.FromHours(9);
    private bool _loaded;

    public PortalSessionState Current { get; private set; } = new();

    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
        {
            if (IsExpired(Current))
            {
                await LogoutAsync();
            }
            return;
        }

        ProtectedBrowserStorageResult<PortalSessionState> result;
        try
        {
            result = await localStorage.GetAsync<PortalSessionState>(StorageKey);
        }
        catch (CryptographicException)
        {
            Current = new PortalSessionState();
            await localStorage.DeleteAsync(StorageKey);
            _loaded = true;
            return;
        }

        if (result.Success && result.Value is not null)
        {
            if (IsExpired(result.Value))
            {
                await localStorage.DeleteAsync(StorageKey);
            }
            else
            {
                Current = result.Value;
                Current.ExpiresAtUtc = DateTime.UtcNow.Add(SessionDuration);
                await localStorage.SetAsync(StorageKey, Current);
            }
        }

        _loaded = true;
    }

    public async Task<bool> LoginEmployeeAsync(string login, string password)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(x => x.Login == login);
        if (employee is null || !passwordService.Verify(employee.Password, password))
        {
            return false;
        }

        Current = new PortalSessionState
        {
            IsEmployee = true,
            EmployeeId = employee.Id,
            DisplayName = employee.DisplayName,
            IsAdmin = employee.IsAdmin,
            ExpiresAtUtc = DateTime.UtcNow.Add(SessionDuration)
        };

        await localStorage.SetAsync(StorageKey, Current);
        _loaded = true;
        return true;
    }

    public async Task<bool> LoginCustomerAsync(string phonePrefix, string phoneNumber, string password)
    {
        string phone;
        try
        {
            phone = PhoneNumberHelper.Compose(phonePrefix, phoneNumber);
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        var customer = await db.Customers.FirstOrDefaultAsync(x => x.PhoneNumber == phone);
        if (customer is null || !passwordService.Verify(customer.PortalPassword, password))
        {
            return false;
        }

        Current = new PortalSessionState
        {
            IsCustomer = true,
            CustomerId = customer.Id,
            DisplayName = customer.PhoneNumber,
            ExpiresAtUtc = DateTime.UtcNow.Add(SessionDuration)
        };

        await localStorage.SetAsync(StorageKey, Current);
        _loaded = true;
        return true;
    }

    public async Task LogoutAsync()
    {
        Current = new PortalSessionState();
        _loaded = true;
        await localStorage.DeleteAsync(StorageKey);
    }

    private static bool IsExpired(PortalSessionState state)
    {
        return state.ExpiresAtUtc.HasValue && state.ExpiresAtUtc.Value <= DateTime.UtcNow;
    }
}
