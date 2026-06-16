using Mayday.Data;
using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Services;

public class KanbanService(AppDbContext db, KanbanRealtimeService realtime)
{
    public async Task<List<KanbanBoard>> GetBoardsAsync()
    {
        await NormalizeEmployeeBoardsAsync();
        await NormalizeServiceCardTitlesAsync();

        return await db.KanbanBoards
            .AsNoTracking()
            .Include(x => x.OwnerEmployee)
            .Include(x => x.Cards.OrderBy(c => c.CreatedAt))
                .ThenInclude(x => x.ServiceTicket)
            .ThenInclude(x => x!.OwnerEmployee)
            .Include(x => x.Cards.OrderBy(c => c.CreatedAt))
                .ThenInclude(x => x.LinkedServiceTicket)
            .Where(x => !x.IsEmployeeBoard || x.OwnerEmployeeId != null || x.Name == "DIAGNOZY")
            .OrderByDescending(x => x.Name == "DIAGNOZY")
            .ThenBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<List<string>> GetBoardNamesAsync()
    {
        await NormalizeEmployeeBoardsAsync();

        return await db.KanbanBoards
            .AsNoTracking()
            .Where(x => !x.IsEmployeeBoard || x.OwnerEmployeeId != null || x.Name == "DIAGNOZY")
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync();
    }

    public async Task<KanbanBoard> EnsureBoardAsync(string boardName)
    {
        var normalized = boardName.Trim();
        var board = await db.KanbanBoards.FirstOrDefaultAsync(x => x.Name.ToLower() == normalized.ToLower());
        if (board is not null)
        {
            return board;
        }

        board = new KanbanBoard
        {
            Name = normalized,
            CreatedAt = DateTime.Now
        };

        db.KanbanBoards.Add(board);
        await db.SaveChangesAsync();
        return board;
    }

    public async Task<bool> CreateBoardAsync(string boardName)
    {
        if (string.IsNullOrWhiteSpace(boardName))
        {
            return false;
        }

        var normalized = boardName.Trim();
        var existingBoard = await db.KanbanBoards
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Name.ToLower() == normalized.ToLower());
        if (existingBoard is not null)
        {
            return false;
        }

        var board = new KanbanBoard
        {
            Name = normalized,
            CreatedAt = DateTime.Now
        };

        db.KanbanBoards.Add(board);
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("board-created", BoardId: board.Id));
        return true;
    }

    public async Task<KanbanBoard> CreateEmployeeBoardAsync(string boardName, int employeeId)
    {
        var normalized = boardName.Trim();
        var board = await db.KanbanBoards.FirstOrDefaultAsync(x => x.Name == normalized);
        if (board is null)
        {
            board = new KanbanBoard
            {
                Name = normalized,
                CreatedAt = DateTime.Now
            };
            db.KanbanBoards.Add(board);
        }

        board.IsEmployeeBoard = true;
        board.OwnerEmployeeId = employeeId;
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("board-created", BoardId: board.Id));
        return board;
    }

    public async Task AddManualCardAsync(string boardName, string title, KanbanColumn column, string createdBy)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        var board = await EnsureBoardAsync(boardName);
        var card = new KanbanCard
        {
            KanbanBoardId = board.Id,
            Title = title.Trim(),
            Column = column,
            AccentColor = "neutral",
            CreatedBy = createdBy,
            CreatedAt = DateTime.Now
        };

        db.KanbanCards.Add(card);
        await db.SaveChangesAsync();

        db.KanbanTicketHistoryEntries.Add(new KanbanTicketHistoryEntry
        {
            KanbanCardId = card.Id,
            ServiceTicketId = null,
            ActionType = "created",
            ToBoardName = board.Name,
            Author = createdBy,
            CardTitleSnapshot = card.Title,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("card-created", BoardId: board.Id, CardId: card.Id));
    }

    public async Task AddOrUpdateServiceTicketCardAsync(int serviceTicketId, string boardName, string title, string createdBy)
    {
        var board = await EnsureBoardAsync(boardName);
        var existingCard = await db.KanbanCards.FirstOrDefaultAsync(x => x.ServiceTicketId == serviceTicketId);
        var linkedTicketCode = title.Split(" - ", 2, StringSplitOptions.TrimEntries)[0];

        if (existingCard is null)
        {
            var card = new KanbanCard
            {
                KanbanBoardId = board.Id,
                Title = title,
                Column = KanbanColumn.ToDo,
                ServiceTicketId = serviceTicketId,
                LinkedServiceTicketId = serviceTicketId,
                LinkedTicketCodeSnapshot = linkedTicketCode,
                CreatedBy = createdBy,
                CreatedAt = DateTime.Now
            };

            db.KanbanCards.Add(card);
            await db.SaveChangesAsync();

            db.KanbanTicketHistoryEntries.Add(new KanbanTicketHistoryEntry
            {
                KanbanCardId = card.Id,
                ServiceTicketId = serviceTicketId,
                ActionType = "created",
                ToBoardName = board.Name,
                Author = createdBy,
                CardTitleSnapshot = card.Title,
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            existingCard.KanbanBoardId = board.Id;
            existingCard.LinkedServiceTicketId = serviceTicketId;
            existingCard.LinkedTicketCodeSnapshot = linkedTicketCode;
            if (!existingCard.IsTitleCustomized)
            {
                existingCard.Title = title;
            }
        }

        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("service-card-updated", BoardId: board.Id, ServiceTicketId: serviceTicketId));
    }

    public async Task UpdateServiceTicketCardTitleAsync(int serviceTicketId, string title)
    {
        var existingCard = await db.KanbanCards.FirstOrDefaultAsync(x => x.ServiceTicketId == serviceTicketId);
        if (existingCard is null || existingCard.IsTitleCustomized)
        {
            return;
        }

        existingCard.Title = title;
        existingCard.LinkedTicketCodeSnapshot = title.Split(' ', 2, StringSplitOptions.TrimEntries)[0];
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("card-updated", BoardId: existingCard.KanbanBoardId, CardId: existingCard.Id, ServiceTicketId: serviceTicketId));
    }

    public async Task MoveCardAsync(int cardId, int targetBoardId, KanbanColumn column, string movedBy)
    {
        var card = await db.KanbanCards
            .Include(x => x.KanbanBoard)
            .FirstAsync(x => x.Id == cardId);
        var targetBoard = await db.KanbanBoards.FirstAsync(x => x.Id == targetBoardId);
        var boardChanged = card.KanbanBoardId != targetBoardId;

        if (boardChanged)
        {
            db.KanbanTicketHistoryEntries.Add(new KanbanTicketHistoryEntry
            {
                KanbanCardId = card.Id,
                ServiceTicketId = card.ServiceTicketId,
                ActionType = "moved",
                FromBoardName = card.KanbanBoard.Name,
                ToBoardName = targetBoard.Name,
                Author = movedBy,
                CardTitleSnapshot = card.Title,
                CreatedAt = DateTime.Now
            });
        }

        card.KanbanBoardId = targetBoardId;
        card.Column = column;
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("card-moved", BoardId: targetBoardId, CardId: card.Id, ServiceTicketId: card.ServiceTicketId));
    }

    public async Task DeleteCardAsync(int cardId)
    {
        var card = await db.KanbanCards.FirstAsync(x => x.Id == cardId);
        var boardId = card.KanbanBoardId;
        var serviceTicketId = card.ServiceTicketId;
        db.KanbanCards.Remove(card);
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("card-deleted", BoardId: boardId, CardId: cardId, ServiceTicketId: serviceTicketId));
    }

    public async Task<int> GetBoardCardsCountAsync(int boardId)
    {
        return await db.KanbanCards.CountAsync(x => x.KanbanBoardId == boardId);
    }

    public async Task<KanbanBoard?> GetEmployeeBoardByEmployeeIdAsync(int employeeId)
    {
        return await db.KanbanBoards.FirstOrDefaultAsync(x => x.OwnerEmployeeId == employeeId && x.IsEmployeeBoard);
    }

    public async Task<bool> DeleteBoardIfEmptyAsync(int boardId)
    {
        var board = await db.KanbanBoards.FirstAsync(x => x.Id == boardId);
        var hasCards = await db.KanbanCards.AnyAsync(x => x.KanbanBoardId == boardId);
        if (hasCards)
        {
            return false;
        }

        db.KanbanBoards.Remove(board);
        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("board-deleted", BoardId: boardId));
        return true;
    }

    public async Task<List<KanbanTicketHistoryEntry>> GetCardHistoryAsync(int cardId)
    {
        return await db.KanbanTicketHistoryEntries
            .AsNoTracking()
            .Where(x => x.KanbanCardId == cardId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task UpdateCardAsync(int cardId, string title, string accentColor, string? linkedTicketCode)
    {
        var card = await db.KanbanCards
            .Include(x => x.ServiceTicket)
            .FirstAsync(x => x.Id == cardId);

        var normalizedTitle = title.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedTitle))
        {
            card.Title = normalizedTitle;
            card.IsTitleCustomized = true;
        }

        card.AccentColor = NormalizeAccentColor(accentColor);

        var normalizedTicketCode = string.IsNullOrWhiteSpace(linkedTicketCode)
            ? null
            : linkedTicketCode.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedTicketCode))
        {
            if (card.ServiceTicketId.HasValue)
            {
                card.LinkedServiceTicketId = card.ServiceTicketId;
                card.LinkedTicketCodeSnapshot = card.ServiceTicket?.TicketCode ?? card.LinkedTicketCodeSnapshot;
            }
            else
            {
                card.LinkedServiceTicketId = null;
                card.LinkedTicketCodeSnapshot = null;
            }
        }
        else
        {
            var linkedTicket = await db.ServiceTickets
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TicketCode == normalizedTicketCode);

            card.LinkedServiceTicketId = linkedTicket?.Id;
            card.LinkedTicketCodeSnapshot = linkedTicket?.TicketCode ?? normalizedTicketCode;
        }

        await db.SaveChangesAsync();
        await realtime.PublishAsync(new KanbanRealtimeMessage("card-updated", BoardId: card.KanbanBoardId, CardId: cardId, ServiceTicketId: card.ServiceTicketId ?? card.LinkedServiceTicketId));
    }

    private static string NormalizeAccentColor(string? accentColor)
    {
        return accentColor?.Trim().ToLowerInvariant() switch
        {
            "red" => "red",
            "yellow" => "yellow",
            "green" => "green",
            "blue" => "blue",
            "purple" => "purple",
            "neutral" => "neutral",
            _ => string.Empty
        };
    }

    private async Task NormalizeEmployeeBoardsAsync()
    {
        var employees = await db.Employees.Select(x => new { x.Id, x.DisplayName }).ToListAsync();
        var boards = await db.KanbanBoards.ToListAsync();
        var changed = false;

        foreach (var board in boards)
        {
            if (board.Name == "DIAGNOZY")
            {
                continue;
            }

            if (board.OwnerEmployeeId.HasValue && employees.All(e => e.Id != board.OwnerEmployeeId.Value))
            {
                board.OwnerEmployeeId = null;
                changed = true;
            }

            var matchingEmployee = employees.FirstOrDefault(e => e.DisplayName == board.Name);

            if (matchingEmployee is not null)
            {
                if (board.OwnerEmployeeId != matchingEmployee.Id || !board.IsEmployeeBoard)
                {
                    board.OwnerEmployeeId = matchingEmployee.Id;
                    board.IsEmployeeBoard = true;
                    changed = true;
                }
            }
            else if (!board.OwnerEmployeeId.HasValue && board.IsEmployeeBoard)
            {
                board.IsEmployeeBoard = false;
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync();
        }
    }

    private async Task NormalizeServiceCardTitlesAsync()
    {
        var cards = await db.KanbanCards
            .Include(x => x.ServiceTicket)
            .Where(x => x.ServiceTicketId != null && x.ServiceTicket != null)
            .ToListAsync();

        var changed = false;
        foreach (var card in cards)
        {
            var expectedTitle = $"{card.ServiceTicket!.TicketCode} {card.ServiceTicket.Brand}".Trim();
            if (!card.IsTitleCustomized && card.Title != expectedTitle)
            {
                card.Title = expectedTitle;
                changed = true;
            }

            if (card.LinkedServiceTicketId != card.ServiceTicket.Id)
            {
                card.LinkedServiceTicketId = card.ServiceTicket.Id;
                changed = true;
            }

            if (card.LinkedTicketCodeSnapshot != card.ServiceTicket.TicketCode)
            {
                card.LinkedTicketCodeSnapshot = card.ServiceTicket.TicketCode;
                changed = true;
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync();
        }
    }
}
