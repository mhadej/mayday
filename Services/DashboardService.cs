using Mayday.Data;
using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class DashboardService(AppDbContext db)
{
    public async Task<DashboardSnapshot> GetSnapshotAsync(DashboardFilter filter)
    {
        var baseQuery = db.ServiceTickets
            .Include(x => x.OwnerEmployee)
            .Include(x => x.Customer)
            .Include(x => x.Notes)
            .AsQueryable();

        if (filter.ReceivedDateFrom.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.ReceivedAt.Date >= filter.ReceivedDateFrom.Value.Date);
        }

        if (filter.ReceivedDateTo.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.ReceivedAt.Date <= filter.ReceivedDateTo.Value.Date);
        }

        if (filter.ClosedDateFrom.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.ClosedAt.HasValue && x.ClosedAt.Value.Date >= filter.ClosedDateFrom.Value.Date);
        }

        if (filter.ClosedDateTo.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.ClosedAt.HasValue && x.ClosedAt.Value.Date <= filter.ClosedDateTo.Value.Date);
        }

        var statsQuery = baseQuery;
        var listQuery = baseQuery;

        if (!filter.IncludeClosed)
        {
            listQuery = listQuery.Where(x => x.IsOpen);
        }

        if (filter.Tags != TicketTags.None)
        {
            listQuery = listQuery.Where(x => (x.Tags & filter.Tags) == filter.Tags);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var text = filter.SearchText.Trim().ToLower();
            listQuery = listQuery.Where(x =>
                x.TicketCode.ToLower().Contains(text) ||
                x.Brand.ToLower().Contains(text) ||
                x.Model.ToLower().Contains(text) ||
                x.Customer.PhoneNumber.Contains(text) ||
                (x.Customer.Email ?? string.Empty).ToLower().Contains(text) ||
                x.IssueDescription.ToLower().Contains(text) ||
                x.CustomTags.ToLower().Contains(text) ||
                (x.StorageLocation ?? string.Empty).ToLower().Contains(text) ||
                (filter.SearchInNotes && x.Notes.Any(n => n.Content.ToLower().Contains(text))));
        }

        var visibleTickets = await listQuery
            .OrderByDescending(x => x.ReceivedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        if (filter.CustomTags.Count > 0)
        {
            visibleTickets = visibleTickets
                .Where(ticket =>
                {
                    var tags = CustomTagHelper.Parse(ticket.CustomTags);
                    return filter.CustomTags.All(tag => tags.Contains(tag, StringComparer.OrdinalIgnoreCase));
                })
                .ToList();
        }

        return new DashboardSnapshot
        {
            AllTickets = await statsQuery.CountAsync(),
            RequireDiagnosis = await statsQuery.CountAsync(x => (x.Tags & TicketTags.RequiresDiagnosis) == TicketTags.RequiresDiagnosis && x.IsOpen),
            ReadyForPickup = await statsQuery.CountAsync(x => (x.Tags & TicketTags.ReadyForPickup) == TicketTags.ReadyForPickup && x.IsOpen),
            ClosedTickets = await statsQuery.CountAsync(x => !x.IsOpen),
            VisibleTickets = visibleTickets
        };
    }

    public async Task<List<string>> GetAvailableCustomTagsAsync()
    {
        var serialized = await db.ServiceTickets
            .AsNoTracking()
            .Select(x => x.CustomTags)
            .ToListAsync();

        return serialized
            .SelectMany(CustomTagHelper.Parse)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();
    }

    public async Task<ServiceStatsViewModel> GetStatsAsync(DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var query = db.ServiceTickets.AsNoTracking().AsQueryable();
        if (dateFrom.HasValue)
        {
            query = query.Where(x => x.ReceivedAt.Date >= dateFrom.Value.Date);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(x => x.ReceivedAt.Date <= dateTo.Value.Date);
        }

        var tickets = await query.ToListAsync();
        var sixMonthsAgo = DateTime.Today.AddMonths(-5);

        var monthly = tickets
            .Where(x => x.ReceivedAt.Date >= new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1))
            .GroupBy(x => new DateTime(x.ReceivedAt.Year, x.ReceivedAt.Month, 1))
            .OrderBy(x => x.Key)
            .Select(x => new MonthlyTicketStat { Label = x.Key.ToString("MM.yyyy"), Count = x.Count() })
            .ToList();

        var brands = tickets
            .Where(x => !string.IsNullOrWhiteSpace(x.Brand))
            .GroupBy(x => x.Brand)
            .OrderByDescending(x => x.Count())
            .Take(8)
            .Select(x => new BrandStat { Brand = x.Key, Count = x.Count() })
            .ToList();

        return new ServiceStatsViewModel
        {
            MonthlyTickets = monthly,
            BrandStats = brands,
            ComplaintCount = tickets.Count(x => (x.Tags & TicketTags.Complaint) == TicketTags.Complaint),
            TotalProfit = tickets.Sum(x => x.TotalProfit),
            TotalLaborCost = tickets.Sum(x => x.LaborCost),
            TotalPartsCost = tickets.Sum(x => x.PartsCost)
        };
    }
}
