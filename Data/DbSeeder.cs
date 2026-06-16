using Mayday.Models;
using Mayday.Services;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, AccountPasswordService passwordService)
    {
        if (!await db.Employees.AnyAsync())
        {
            db.Employees.AddRange(
                new Employee { Login = "admin", Password = passwordService.Hash("ADMN"), DisplayName = "Administrator", IsAdmin = true },
                new Employee { Login = "serwis", Password = passwordService.Hash("SRWS"), DisplayName = "Jan Serwisant" });
        }

        if (!await db.Customers.AnyAsync())
        {
            db.Customers.Add(new Customer
            {
                PhoneNumber = "+48 501234567",
                Email = "klient@test.pl",
                PortalPassword = passwordService.Hash("KLNT")
            });
        }

        await db.SaveChangesAsync();

        await EnsureDefaultBoardsAsync(db);
        await EnsureKnowledgeBaseAsync(db);
        await EnsureManagedTagsAsync(db);
        await EnsureDocumentTemplatesAsync(db);

        if (!await db.ServiceTickets.AnyAsync())
        {
            var customer = await db.Customers.FirstAsync();
            var owner = await db.Employees.FirstAsync(x => x.Login == "serwis");

            var yellowTicket = new ServiceTicket
            {
                TicketCode = "DD001",
                CustomerId = customer.Id,
                OwnerEmployeeId = owner.Id,
                Tags = TicketTags.RequiresDiagnosis | TicketTags.RegularCustomer,
                Brand = "Lenovo",
                Model = "ThinkPad T480",
                SerialNumber = "LEN-001-XYZ",
                MotherboardModel = "LNV-BOARD-48",
                IssueDescription = "Laptop nie uruchamia się po podłączeniu zasilacza.",
                CustomerRemarks = "Klient prosi o kontakt mailowy.",
                LaptopPassword = "1234",
                Accessories = AccessoryFlags.Charger | AccessoryFlags.Bag,
                ExpectedCompletionDate = DateTime.Today.AddDays(5),
                ReceivedAt = DateTime.Today.AddDays(-2),
                StorageLocation = "Półka A3",
                UploadToken = Guid.NewGuid()
            };

            var redTicket = new ServiceTicket
            {
                TicketCode = "DD002",
                CustomerId = customer.Id,
                OwnerEmployeeId = owner.Id,
                Tags = TicketTags.RequiresDiagnosis,
                Brand = "Dell",
                Model = "Latitude 5420",
                SerialNumber = "DELL-002-XYZ",
                IssueDescription = "Laptop wyłącza się kilka minut po uruchomieniu.",
                CustomerRemarks = "Sprzęt potrzebny klientowi możliwie szybko.",
                Accessories = AccessoryFlags.Charger,
                ExpectedCompletionDate = DateTime.Today.AddDays(1),
                ReceivedAt = DateTime.Today.AddDays(-1),
                StorageLocation = "Półka B1",
                UploadToken = Guid.NewGuid()
            };

            var greenTicket = new ServiceTicket
            {
                TicketCode = "DD003",
                CustomerId = customer.Id,
                OwnerEmployeeId = owner.Id,
                Tags = TicketTags.RequiresDiagnosis,
                Brand = "Asus",
                Model = "VivoBook 15",
                SerialNumber = "ASUS-003-XYZ",
                IssueDescription = "Klawiatura nie reaguje na część naciśnięć.",
                CustomerRemarks = "Klient nie potrzebuje pilnej realizacji.",
                Accessories = AccessoryFlags.Bag,
                ExpectedCompletionDate = DateTime.Today.AddDays(10),
                ReceivedAt = DateTime.Today,
                StorageLocation = "Półka C2",
                UploadToken = Guid.NewGuid()
            };

            db.ServiceTickets.AddRange(yellowTicket, redTicket, greenTicket);
            await db.SaveChangesAsync();

            db.TicketNotes.AddRange(
                CreateInitialTicketNote(yellowTicket.Id, owner.DisplayName),
                CreateInitialTicketNote(redTicket.Id, owner.DisplayName),
                CreateInitialTicketNote(greenTicket.Id, owner.DisplayName));

            await db.SaveChangesAsync();
        }

        await EnsureTicketCardsAsync(db);
    }

    private static TicketNote CreateInitialTicketNote(int ticketId, string author)
    {
        return new TicketNote
        {
            ServiceTicketId = ticketId,
            Content = TicketEditorModel.DefaultInitialClientNote,
            IsVisibleToClient = true,
            Author = author,
            CreatedAt = DateTime.Now
        };
    }

    private static async Task EnsureManagedTagsAsync(AppDbContext db)
    {
        var existingTags = await db.ManagedTags.ToListAsync();
        var nextOrder = existingTags.Select(x => (int?)x.DisplayOrder).Max() ?? 0;

        foreach (var definition in ManagedTagCatalog.SystemDefinitions)
        {
            var existing = existingTags.FirstOrDefault(x => x.Name.Equals(definition.Name, StringComparison.OrdinalIgnoreCase));
            existing ??= existingTags.FirstOrDefault(x => x.TicketTagValue == (int)definition.Value);
            if (existing is null)
            {
                var tag = new ManagedTag
                {
                    Name = definition.Name,
                    TicketTagValue = (int)definition.Value,
                    AccentColor = string.Empty,
                    DisplayOrder = ++nextOrder,
                    CreatedAt = DateTime.Now
                };

                db.ManagedTags.Add(tag);
                existingTags.Add(tag);
            }
            else
            {
                existing.TicketTagValue = (int)definition.Value;
            }
        }

        var existingCustomTags = await db.ServiceTickets
            .Select(x => x.CustomTags)
            .ToListAsync();

        var names = existingCustomTags
            .SelectMany(CustomTagHelper.Parse)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (names.Count == 0)
        {
            await db.SaveChangesAsync();
            return;
        }

        foreach (var name in names.Where(name => !existingTags.Select(x => x.Name).Contains(name, StringComparer.OrdinalIgnoreCase)))
        {
            db.ManagedTags.Add(new ManagedTag
            {
                Name = name,
                DisplayOrder = ++nextOrder,
                CreatedAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureKnowledgeBaseAsync(AppDbContext db)
    {
        if (await db.KnowledgeBaseItems.AnyAsync())
        {
            return;
        }

        var now = DateTime.Now;
        var pc = new KnowledgeBaseItem
        {
            Title = "PC",
            ItemType = KnowledgeBaseItemType.Category,
            IconKey = "pc",
            DisplayOrder = 1,
            UpdatedBy = "System",
            CreatedAt = now,
            UpdatedAt = now
        };

        var laptop = new KnowledgeBaseItem
        {
            Title = "Laptop",
            ItemType = KnowledgeBaseItemType.Category,
            IconKey = "laptop",
            DisplayOrder = 2,
            UpdatedBy = "System",
            CreatedAt = now,
            UpdatedAt = now
        };

        db.KnowledgeBaseItems.AddRange(pc, laptop);
        await db.SaveChangesAsync();

        db.KnowledgeBaseItems.AddRange(
            new KnowledgeBaseItem
            {
                Title = "Przegrzewanie się",
                ItemType = KnowledgeBaseItemType.Article,
                ParentId = laptop.Id,
                Causes = "Kurz w układzie chłodzenia, wyschnięta pasta termoprzewodząca, uszkodzony wentylator.",
                DiagnosticSteps = "Sprawdź temperatury pod obciążeniem, oceń stan radiatora i wentylatora, wykonaj oględziny po demontażu dolnej pokrywy.",
                Tips = "Po konserwacji zawsze wykonaj test obciążeniowy i sprawdź kulturę pracy wentylatora.",
                DisplayOrder = 1,
                UpdatedBy = "System",
                CreatedAt = now,
                UpdatedAt = now
            },
            new KnowledgeBaseItem
            {
                Title = "Uszkodzone zawiasy",
                ItemType = KnowledgeBaseItemType.Article,
                ParentId = laptop.Id,
                Causes = "Pęknięte mocowania, zapieczone zawiasy, wcześniejsze klejenie obudowy.",
                DiagnosticSteps = "Oceń luzy pokrywy, sprawdź punkty mocowania w klapie i kadłubku, oceń czy zawiasy pracują z równym oporem.",
                Tips = "Przed montażem nowych elementów warto zmniejszyć opór zawiasów, żeby nie uszkodzić ponownie obudowy.",
                DisplayOrder = 2,
                UpdatedBy = "System",
                CreatedAt = now,
                UpdatedAt = now
            },
            new KnowledgeBaseItem
            {
                Title = "Konserwacja układu chłodzenia",
                ItemType = KnowledgeBaseItemType.Article,
                ParentId = laptop.Id,
                Causes = "Regularny serwis profilaktyczny lub wysokie temperatury pracy.",
                DiagnosticSteps = "Rozbierz urządzenie, usuń kurz, wymień pastę i termopady w razie potrzeby, złóż i przetestuj.",
                Tips = "Rób dokumentację zdjęciową kolejności śrub przy mniej typowych konstrukcjach.",
                DisplayOrder = 3,
                UpdatedBy = "System",
                CreatedAt = now,
                UpdatedAt = now
            });

        await db.SaveChangesAsync();
    }

    private static async Task EnsureDefaultBoardsAsync(AppDbContext db)
    {
        if (!await db.KanbanBoards.AnyAsync(x => x.Name == "DIAGNOZY"))
        {
            db.KanbanBoards.Add(new KanbanBoard
            {
                Name = "DIAGNOZY",
                IsEmployeeBoard = false,
                CreatedAt = DateTime.Now
            });
        }

        var employees = await db.Employees.Select(x => new { x.Id, x.DisplayName }).ToListAsync();
        foreach (var employee in employees)
        {
            var existingBoard = await db.KanbanBoards.FirstOrDefaultAsync(x => x.Name == employee.DisplayName);
            if (existingBoard is null)
            {
                db.KanbanBoards.Add(new KanbanBoard
                {
                    Name = employee.DisplayName,
                    IsEmployeeBoard = true,
                    OwnerEmployeeId = employee.Id,
                    CreatedAt = DateTime.Now
                });
            }
            else
            {
                existingBoard.IsEmployeeBoard = true;
                existingBoard.OwnerEmployeeId = employee.Id;
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureTicketCardsAsync(AppDbContext db)
    {
        var diagnosisBoard = await db.KanbanBoards.FirstAsync(x => x.Name == "DIAGNOZY");
        var ticketsWithoutCards = await db.ServiceTickets
            .Where(ticket => !db.KanbanCards.Any(card => card.ServiceTicketId == ticket.Id))
            .ToListAsync();

        foreach (var ticket in ticketsWithoutCards)
        {
            db.KanbanCards.Add(new KanbanCard
            {
                KanbanBoardId = diagnosisBoard.Id,
                Title = $"{ticket.TicketCode} {ticket.Brand}",
                Column = KanbanColumn.ToDo,
                ServiceTicketId = ticket.Id,
                LinkedServiceTicketId = ticket.Id,
                LinkedTicketCodeSnapshot = ticket.TicketCode,
                CreatedBy = ticket.OwnerEmployeeId.HasValue ? "System" : "System",
                CreatedAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureDocumentTemplatesAsync(AppDbContext db)
    {
        if (await db.DocumentTemplates.AnyAsync())
        {
            return;
        }

        var now = DateTime.Now;
        db.DocumentTemplates.AddRange(
            new DocumentTemplate
            {
                Name = "PRZYJĘCIE",
                Slug = "reception",
                Kicker = "Dokument serwisowy",
                Title = "PRZYJĘCIE",
                UseEnglishLabels = false,
                PortalNote = "Status zgłoszenia można sprawdzić pod poniższym adresem:",
                PolicyLines = string.Join(Environment.NewLine,
                    "Jeżeli klient zapomni hasła do panelu, może zadzwonić do serwisu i zresetujemy dostęp.",
                    "Odbiór urządzenia jest możliwy wyłącznie po podaniu numeru zgłoszenia oraz numeru telefonu klienta.",
                    "Termin realizacji może się różnić od wstępnie podanego z uwagi na diagnozę, dostępność podzespołów, dostawę i inne czynniki techniczne. O wszystkich zmianach informujemy klienta na bieżąco.",
                    "Koszt naprawy jest każdorazowo uzgadniany z klientem przed wykonaniem odpłatnej usługi."),
                PrivacyTitle = "Informacja RODO / GDPR",
                PrivacyNotice = "Klient przyjmuje do wiadomości, że dane osobowe są przetwarzane wyłącznie w celu realizacji usługi serwisowej, kontaktu w sprawie naprawy, rozliczeń oraz obowiązków prawnych. Dane są odpowiednio zabezpieczone i udostępniane wyłącznie upoważnionym osobom.",
                StaffSignatureLabel = "Pieczęć i podpis przyjmującego",
                CustomerSignatureLabel = "Podpis klienta",
                DisplayOrder = 1,
                CreatedAt = now,
                UpdatedAt = now
            },
            new DocumentTemplate
            {
                Name = "ODBIÓR",
                Slug = "pickup",
                Kicker = "Dokument serwisowy",
                Title = "ODBIÓR",
                UseEnglishLabels = false,
                PortalNote = "Status zgłoszenia i historię serwisu można sprawdzić pod poniższym adresem:",
                PolicyLines = string.Join(Environment.NewLine,
                    "Jeżeli klient zapomni hasła do panelu, może zadzwonić do serwisu i zresetujemy dostęp.",
                    "Odbiór urządzenia jest możliwy wyłącznie po podaniu numeru zgłoszenia oraz numeru telefonu klienta.",
                    "Klient potwierdza odbiór urządzenia wraz z wymienionymi akcesoriami.",
                    "Koszt naprawy został wcześniej uzgodniony z klientem."),
                PrivacyTitle = "Informacja RODO / GDPR",
                PrivacyNotice = "Klient przyjmuje do wiadomości, że dane osobowe są przetwarzane wyłącznie w celu realizacji usługi serwisowej, kontaktu w sprawie naprawy, rozliczeń oraz obowiązków prawnych. Dane są odpowiednio zabezpieczone i udostępniane wyłącznie upoważnionym osobom.",
                StaffSignatureLabel = "Pieczęć i podpis wydającego",
                CustomerSignatureLabel = "Podpis odbierającego",
                DisplayOrder = 2,
                CreatedAt = now,
                UpdatedAt = now
            },
            new DocumentTemplate
            {
                Name = "RECEIVAL",
                Slug = "receival",
                Kicker = "Service document",
                Title = "RECEIVAL",
                UseEnglishLabels = true,
                PortalNote = "Ticket status can be checked using the link below:",
                PolicyLines = string.Join(Environment.NewLine,
                    "If you forget your portal password, please call us and we will reset it.",
                    "Collection is possible only after providing the ticket number and the customer's phone number.",
                    "The completion date may change depending on diagnostics, parts availability, delivery, and other technical factors. We keep the customer informed about every important change.",
                    "The final repair cost is always agreed with the customer before proceeding with paid work."),
                PrivacyTitle = "GDPR notice",
                PrivacyNotice = "The customer acknowledges that personal data is processed only for service handling, communication regarding the repair, financial settlement, and legal obligations. Data is protected and made available only to authorized personnel.",
                StaffSignatureLabel = "Service stamp and signature",
                CustomerSignatureLabel = "Customer signature",
                DisplayOrder = 3,
                CreatedAt = now,
                UpdatedAt = now
            },
            new DocumentTemplate
            {
                Name = "COLLECTION",
                Slug = "collection",
                Kicker = "Service document",
                Title = "COLLECTION",
                UseEnglishLabels = true,
                PortalNote = "Ticket history can still be checked using the link below:",
                PolicyLines = string.Join(Environment.NewLine,
                    "If you forget your portal password, please call us and we will reset it.",
                    "Collection is possible only after providing the ticket number and the customer's phone number.",
                    "The customer confirms that the device and listed accessories were collected.",
                    "The final repair cost was agreed with the customer before the device was released."),
                PrivacyTitle = "GDPR notice",
                PrivacyNotice = "The customer acknowledges that personal data is processed only for service handling, communication regarding the repair, financial settlement, and legal obligations. Data is protected and made available only to authorized personnel.",
                StaffSignatureLabel = "Service stamp and signature",
                CustomerSignatureLabel = "Collector signature",
                DisplayOrder = 4,
                CreatedAt = now,
                UpdatedAt = now
            });

        await db.SaveChangesAsync();
    }
}
