using Mayday.Data;
using Mayday.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Mayday.Services;

public sealed record OnlineTicketInviteResult(OnlineTicketInvite Invite, EmailSendResult EmailResult);
public sealed record OnlineTicketSubmissionResult(bool Success, string Message, ServiceTicket? Ticket);
public sealed record StaffTicketCreationResult(ServiceTicket Ticket, string? GeneratedPassword, EmailSendResult ReceptionEmailResult);
public sealed record CustomerDataConflict(
    string EnteredPhoneNumber,
    string EnteredEmail,
    string? ExistingEmailForPhone,
    string? ExistingPhoneForEmail)
{
    public bool PhoneHasDifferentEmail => ExistingEmailForPhone is not null;
    public bool EmailHasDifferentPhone => ExistingPhoneForEmail is not null;
    public bool HasConflict => PhoneHasDifferentEmail || EmailHasDifferentPhone;
}

public class TicketService(
    AppDbContext db,
    IWebHostEnvironment environment,
    KanbanService kanbanService,
    EmailService emailService,
    NavigationManager navigation,
    AccountPasswordService passwordService)
{
    public const int MaxAttachmentFiles = 10;
    public const long MaxAttachmentFileBytes = 10 * 1024 * 1024;
    public const string AcceptedImageFileTypes = ".jpg, .jpeg, .png, .webp, .gif, .bmp, .heic, .heif, .tif, .tiff";
    private static readonly HashSet<string> AcceptedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".gif",
        ".bmp",
        ".heic",
        ".heif",
        ".tif",
        ".tiff"
    };

    public async Task<List<Employee>> GetEmployeesAsync() =>
        await db.Employees.OrderBy(x => x.DisplayName).ToListAsync();

    public async Task<CustomerDataConflict?> GetCustomerDataConflictAsync(string phonePrefix, string phoneNumber, string? email)
    {
        var normalizedPhoneNumber = PhoneNumberHelper.Compose(phonePrefix, phoneNumber);
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (normalizedEmail is null)
        {
            return null;
        }

        var customerWithPhone = await db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PhoneNumber == normalizedPhoneNumber);
        var existingPhoneForEmail = await db.Customers
            .AsNoTracking()
            .Where(x => x.Email != null
                && x.Email.ToLower() == normalizedEmail.ToLower()
                && x.PhoneNumber != normalizedPhoneNumber)
            .Select(x => x.PhoneNumber)
            .FirstOrDefaultAsync();

        var existingEmailForPhone = customerWithPhone is not null
            && !string.Equals(customerWithPhone.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)
                ? customerWithPhone.Email ?? string.Empty
                : null;
        var conflict = new CustomerDataConflict(
            normalizedPhoneNumber,
            normalizedEmail,
            existingEmailForPhone,
            existingPhoneForEmail);
        return conflict.HasConflict ? conflict : null;
    }

    public async Task<ServiceTicket?> GetTicketAsync(int id) =>
        await db.ServiceTickets
            .Include(x => x.Customer)
            .Include(x => x.OwnerEmployee)
            .Include(x => x.Notes)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<ServiceTicket?> GetTicketByTokenAsync(Guid token) =>
        await db.ServiceTickets
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.UploadToken == token);

    public async Task<List<ServiceTicket>> GetCustomerTicketsAsync(int customerId) =>
        await db.ServiceTickets
            .Include(x => x.OwnerEmployee)
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.ReceivedAt)
            .ToListAsync();

    public async Task<OnlineTicketInvite?> GetOnlineTicketInviteAsync(Guid token) =>
        await db.OnlineTicketInvites
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Token == token);

    public async Task<OnlineTicketInviteResult> CreateOnlineTicketInviteAsync(string email, string author)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Podaj adres email klienta.");
        }

        var invite = new OnlineTicketInvite
        {
            Token = Guid.NewGuid(),
            Email = email.Trim(),
            CreatedBy = author,
            CreatedAt = DateTime.Now,
            ExpiresAt = DateTime.Now.AddDays(7)
        };

        db.OnlineTicketInvites.Add(invite);
        await db.SaveChangesAsync();

        var result = await emailService.SendAsync(BuildOnlineTicketInviteEmail(invite));
        return new OnlineTicketInviteResult(invite, result);
    }

    public async Task<OnlineTicketSubmissionResult> CreateTicketFromOnlineInviteAsync(
        Guid token,
        OnlineTicketFormModel model,
        IReadOnlyList<IBrowserFile> files)
    {
        ValidateAttachments(files);

        var invite = await db.OnlineTicketInvites.FirstOrDefaultAsync(x => x.Token == token);
        if (invite is null)
        {
            return new OnlineTicketSubmissionResult(false, "Link nie istnieje albo jest nieprawidłowy.", null);
        }

        if (invite.UsedAt.HasValue)
        {
            return new OnlineTicketSubmissionResult(false, "Ten link został już wykorzystany.", null);
        }

        if (invite.ExpiresAt < DateTime.Now)
        {
            return new OnlineTicketSubmissionResult(false, "Ten link wygasł. Skontaktuj się z serwisem, żeby otrzymać nowy.", null);
        }

        var phoneNumber = PhoneNumberHelper.Compose(model.CustomerPhonePrefix, model.CustomerPhone);
        var customer = await db.Customers.FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber);
        string? generatedPassword = null;
        if (customer is null)
        {
            generatedPassword = passwordService.GenerateCustomerPassword();
            customer = new Customer
            {
                PhoneNumber = phoneNumber,
                Email = invite.Email,
                PortalPassword = passwordService.Hash(generatedPassword)
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
        }
        else
        {
            customer.Email = invite.Email;
        }

        var receivedAt = DateTime.Today;
        var ticket = new ServiceTicket
        {
            TicketCode = await GenerateTicketCodeAsync(receivedAt),
            Tags = TicketTags.RequiresDiagnosis,
            CustomerId = customer.Id,
            Brand = model.Brand,
            Model = model.Model,
            SerialNumber = model.SerialNumber,
            IssueDescription = model.IssueDescription,
            CustomerRemarks = model.CustomerRemarks,
            LaptopPassword = model.LaptopPassword,
            Accessories = AccessoryFlags.None,
            ReceivedAt = receivedAt,
            ExpectedCompletionDate = null,
            SendEmailNotification = true,
            SendSmsNotification = false,
            IsOpen = true,
            UploadToken = Guid.NewGuid()
        };

        db.ServiceTickets.Add(ticket);
        await db.SaveChangesAsync();

        db.TicketNotes.Add(new TicketNote
        {
            ServiceTicketId = ticket.Id,
            Content = "Zgłoszenie przyjęte przez formularz online.",
            IsVisibleToClient = true,
            Author = "Formularz online",
            CreatedAt = DateTime.Now
        });

        await SaveAttachmentsAsync(ticket.Id, files, false, "Klient - formularz online");
        invite.UsedAt = DateTime.Now;
        invite.CreatedTicketId = ticket.Id;

        await CreateNotificationLogsAsync(ticket, customer, generatedPassword);
        await db.SaveChangesAsync();
        await kanbanService.AddOrUpdateServiceTicketCardAsync(ticket.Id, "DIAGNOZY", $"{ticket.TicketCode} {ticket.Brand}".Trim(), "Formularz online");

        return new OnlineTicketSubmissionResult(true, $"Zgłoszenie {ticket.TicketCode} zostało wysłane do serwisu.", ticket);
    }

    public async Task<StaffTicketCreationResult> CreateTicketAsync(TicketEditorModel model, IReadOnlyList<IBrowserFile> files, string author)
    {
        ValidateAttachments(files);

        var phoneNumber = PhoneNumberHelper.Compose(model.CustomerPhonePrefix, model.CustomerPhone);
        var customer = await db.Customers.FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber);
        string? generatedPassword = null;

        if (customer is null)
        {
            generatedPassword = passwordService.GenerateCustomerPassword();
            customer = new Customer
            {
                PhoneNumber = phoneNumber,
                Email = model.CustomerEmail,
                PortalPassword = passwordService.Hash(generatedPassword)
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
        }
        else if (!string.IsNullOrWhiteSpace(model.CustomerEmail))
        {
            customer.Email = model.CustomerEmail;
        }

        var ticket = new ServiceTicket
        {
            TicketCode = await GenerateTicketCodeAsync(model.ReceivedAt),
            Tags = model.Tags,
            CustomerId = customer.Id,
            OwnerEmployeeId = model.OwnerEmployeeId,
            Brand = model.Brand,
            Model = model.Model,
            SerialNumber = model.SerialNumber,
            MotherboardModel = model.MotherboardModel,
            IssueDescription = model.IssueDescription,
            CustomTags = CustomTagHelper.Serialize(CustomTagHelper.Parse(model.CustomTags)),
            CustomerRemarks = model.CustomerRemarks,
            LaptopPassword = model.LaptopPassword,
            Accessories = model.Accessories,
            OtherAccessories = model.OtherAccessories,
            ExpectedCompletionDate = model.ExpectedCompletionDate,
            ReceivedAt = model.ReceivedAt,
            ClosedAt = null,
            StorageLocation = model.StorageLocation,
            LaborCost = model.LaborCost,
            PartsCost = model.PartsCost,
            TotalCost = CalculateTotalCost(model),
            TotalProfit = CalculateTotalProfit(model),
            SendSmsNotification = model.SendSmsNotification,
            SendEmailNotification = true,
            IsOpen = true,
            UploadToken = Guid.NewGuid()
        };

        db.ServiceTickets.Add(ticket);
        await db.SaveChangesAsync();

        db.TicketNotes.Add(new TicketNote
        {
            ServiceTicketId = ticket.Id,
            Content = GetInitialClientNote(model),
            IsVisibleToClient = true,
            Author = author,
            CreatedAt = DateTime.Now
        });

        await SaveAttachmentsAsync(ticket.Id, files, false, author);
        var receptionEmailResult = await CreateNotificationLogsAsync(ticket, customer, generatedPassword);
        await db.SaveChangesAsync();
        await kanbanService.AddOrUpdateServiceTicketCardAsync(ticket.Id, model.SelectedKanbanBoardName, $"{ticket.TicketCode} {ticket.Brand}".Trim(), author);

        return new StaffTicketCreationResult(ticket, generatedPassword, receptionEmailResult);
    }

    public async Task<CustomerPasswordResetResult> ResetCustomerPortalPasswordAsync(int ticketId)
    {
        var ticket = await db.ServiceTickets
            .Include(x => x.Customer)
            .FirstAsync(x => x.Id == ticketId);

        var customer = ticket.Customer;
        var generatedPassword = passwordService.GenerateCustomerPassword();
        customer.PortalPassword = passwordService.Hash(generatedPassword);
        await db.SaveChangesAsync();

        var emailResult = string.IsNullOrWhiteSpace(customer.Email)
            ? EmailSendResult.Skipped("Klient nie ma ustawionego adresu email.")
            : await emailService.SendAsync(BuildPortalPasswordResetEmail(ticket, customer, generatedPassword));

        db.NotificationLogs.Add(new NotificationLog
        {
            ServiceTicketId = ticket.Id,
            Channel = "Email",
            Recipient = customer.Email ?? "-",
            Message = BuildNotificationMessage("Reset hasła klienta", emailResult),
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        return new CustomerPasswordResetResult(generatedPassword, emailResult, GetPasswordResetMessage(emailResult));
    }

    public async Task UpdateTicketAsync(int id, TicketEditorModel model)
    {
        var ticket = await db.ServiceTickets
            .Include(x => x.Customer)
            .FirstAsync(x => x.Id == id);
        ticket.Tags = model.Tags;
        ticket.Brand = model.Brand;
        ticket.Model = model.Model;
        ticket.SerialNumber = model.SerialNumber;
        ticket.MotherboardModel = model.MotherboardModel;
        ticket.IssueDescription = model.IssueDescription;
        ticket.CustomTags = CustomTagHelper.Serialize(CustomTagHelper.Parse(model.CustomTags));
        ticket.CustomerRemarks = model.CustomerRemarks;
        ticket.LaptopPassword = model.LaptopPassword;
        ticket.Accessories = model.Accessories;
        ticket.OtherAccessories = model.OtherAccessories;
        ticket.ReceivedAt = model.ReceivedAt;
        ticket.ExpectedCompletionDate = model.ExpectedCompletionDate;
        ticket.StorageLocation = model.StorageLocation;
        ticket.LaborCost = model.LaborCost;
        ticket.PartsCost = model.PartsCost;
        ticket.TotalCost = CalculateTotalCost(model);
        ticket.TotalProfit = CalculateTotalProfit(model);
        ticket.OwnerEmployeeId = model.OwnerEmployeeId;
        ticket.SendSmsNotification = model.SendSmsNotification;
        ticket.SendEmailNotification = model.SendEmailNotification;
        await ApplyCustomerUpdateAsync(
            ticket,
            PhoneNumberHelper.Compose(model.CustomerPhonePrefix, model.CustomerPhone),
            string.IsNullOrWhiteSpace(model.CustomerEmail) ? null : model.CustomerEmail.Trim());
        await db.SaveChangesAsync();
        await kanbanService.UpdateServiceTicketCardTitleAsync(ticket.Id, $"{ticket.TicketCode} {ticket.Brand}".Trim());
    }

    public async Task<TicketNote?> AddNoteAsync(int ticketId, string content, bool visibleToClient, string author)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        var note = new TicketNote
        {
            ServiceTicketId = ticketId,
            Content = content.Trim(),
            IsVisibleToClient = visibleToClient,
            Author = author,
            CreatedAt = DateTime.Now
        };

        db.TicketNotes.Add(note);
        await db.SaveChangesAsync();
        return note;
    }

    public async Task<EmailSendResult> SendNoteToClientAsync(int ticketId, string content, string author)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return EmailSendResult.Skipped("Notatka jest pusta.");
        }

        var ticket = await db.ServiceTickets
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == ticketId);

        if (ticket is null)
        {
            return EmailSendResult.Skipped("Nie znaleziono zgłoszenia.");
        }

        if (string.IsNullOrWhiteSpace(ticket.Customer.Email))
        {
            return EmailSendResult.Skipped("Klient nie ma ustawionego adresu email.");
        }

        var request = BuildClientNoteEmail(ticket, ticket.Customer, content.Trim(), author);
        var result = await emailService.SendAsync(request);

        db.NotificationLogs.Add(new NotificationLog
        {
            ServiceTicketId = ticket.Id,
            Channel = "Email",
            Recipient = ticket.Customer.Email,
            Message = BuildNotificationMessage("Notatka do klienta", result),
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
        return result;
    }

    public async Task UpdateNoteAsync(int noteId, string content, bool visibleToClient)
    {
        var note = await db.TicketNotes.FirstAsync(x => x.Id == noteId);
        note.Content = content.Trim();
        note.IsVisibleToClient = visibleToClient;
        await db.SaveChangesAsync();
    }

    public async Task DeleteNoteAsync(int noteId)
    {
        var note = await db.TicketNotes.FirstAsync(x => x.Id == noteId);
        db.TicketNotes.Remove(note);
        await db.SaveChangesAsync();
    }

    public async Task AddAttachmentsAsync(int ticketId, IReadOnlyList<IBrowserFile> files, bool visibleToClient, string uploadedBy)
    {
        ValidateAttachments(files);
        await SaveAttachmentsAsync(ticketId, files, visibleToClient, uploadedBy);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAttachmentAsync(int attachmentId)
    {
        var attachment = await db.TicketAttachments
            .Include(x => x.ServiceTicket)
            .FirstAsync(x => x.Id == attachmentId);

        var relativePath = attachment.StoredPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var absolutePath = Path.Combine(environment.WebRootPath, relativePath);
        if (File.Exists(absolutePath))
        {
            File.Delete(absolutePath);
        }

        db.TicketAttachments.Remove(attachment);
        await db.SaveChangesAsync();
    }

    public async Task CloseTicketAsync(int ticketId, TicketEditorModel model, string employeeLogin)
    {
        await UpdateTicketAsync(ticketId, model);

        var ticket = await db.ServiceTickets.FirstAsync(x => x.Id == ticketId);
        ticket.IsOpen = false;
        ticket.ClosedAt = DateTime.Now;
        ticket.Tags |= TicketTags.PickedUp;

        db.TicketNotes.Add(new TicketNote
        {
            ServiceTicketId = ticketId,
            Content = $"Zamknięto zgłoszenie przez: {employeeLogin} w dniu: {DateTime.Now:dd.MM.yyyy HH:mm}",
            IsVisibleToClient = true,
            Author = employeeLogin,
            CreatedAt = DateTime.Now
        });

        await db.SaveChangesAsync();
    }

    public TicketEditorModel MapToEditor(ServiceTicket ticket)
    {
        var phone = PhoneNumberHelper.Split(ticket.Customer.PhoneNumber);
        return new TicketEditorModel
        {
            Id = ticket.Id,
            Tags = ticket.Tags,
            CustomerPhonePrefix = phone.Prefix,
            CustomerPhone = phone.Number,
            CustomerEmail = ticket.Customer.Email,
            LaptopPassword = ticket.LaptopPassword,
            Brand = ticket.Brand,
            Model = ticket.Model,
            SerialNumber = ticket.SerialNumber,
            MotherboardModel = ticket.MotherboardModel,
            IssueDescription = ticket.IssueDescription,
            CustomTags = string.Join(", ", CustomTagHelper.Parse(ticket.CustomTags)),
            CustomerRemarks = ticket.CustomerRemarks,
            Accessories = ticket.Accessories,
            OtherAccessories = ticket.OtherAccessories,
            ReceivedAt = ticket.ReceivedAt,
            ExpectedCompletionDate = ticket.ExpectedCompletionDate,
            SendSmsNotification = ticket.SendSmsNotification,
            SendEmailNotification = ticket.SendEmailNotification,
            StorageLocation = ticket.StorageLocation,
            LaborCost = ticket.LaborCost,
            PartsCost = ticket.PartsCost,
            TotalCost = ticket.TotalCost,
            TotalProfit = ticket.TotalProfit,
            OwnerEmployeeId = ticket.OwnerEmployeeId
        };
    }

    private static decimal CalculateTotalCost(TicketEditorModel model) => model.LaborCost + model.PartsCost;
    private static decimal CalculateTotalProfit(TicketEditorModel model) => model.LaborCost;
    private static string GetInitialClientNote(TicketEditorModel model) =>
        string.IsNullOrWhiteSpace(model.InitialClientNote)
            ? TicketEditorModel.DefaultInitialClientNote
            : model.InitialClientNote.Trim();

    private async Task ApplyCustomerUpdateAsync(ServiceTicket ticket, string newPhoneNumber, string? newEmail)
    {
        var currentCustomer = await db.Customers
            .Include(x => x.Tickets)
            .FirstAsync(x => x.Id == ticket.CustomerId);

        if (currentCustomer.PhoneNumber == newPhoneNumber)
        {
            currentCustomer.Email = newEmail;
            ticket.Customer = currentCustomer;
            return;
        }

        var targetCustomer = await db.Customers
            .Include(x => x.Tickets)
            .FirstOrDefaultAsync(x => x.PhoneNumber == newPhoneNumber);

        if (targetCustomer is null)
        {
            if (currentCustomer.Tickets.Count == 1)
            {
                currentCustomer.PhoneNumber = newPhoneNumber;
                currentCustomer.Email = newEmail;
                ticket.Customer = currentCustomer;
                return;
            }

            targetCustomer = new Customer
            {
                PhoneNumber = newPhoneNumber,
                Email = newEmail,
                PortalPassword = currentCustomer.PortalPassword
            };

            db.Customers.Add(targetCustomer);
            await db.SaveChangesAsync();
        }
        else if (!string.IsNullOrWhiteSpace(newEmail))
        {
            targetCustomer.Email = newEmail;
        }

        ticket.CustomerId = targetCustomer.Id;
        ticket.Customer = targetCustomer;

        if (currentCustomer.Tickets.Count == 1)
        {
            db.Customers.Remove(currentCustomer);
        }
    }

    private async Task<string> GenerateTicketCodeAsync(DateTime receivedAt)
    {
        var yearCode = (char)('A' + (receivedAt.Year - 2023));
        var monthCode = (char)('A' + (receivedAt.Month - 1));
        var start = new DateTime(receivedAt.Year, receivedAt.Month, 1);
        var end = start.AddMonths(1);
        var count = await db.ServiceTickets.CountAsync(x => x.ReceivedAt >= start && x.ReceivedAt < end);
        return $"{yearCode}{monthCode}{count + 1:000}";
    }

    private async Task<EmailSendResult> CreateNotificationLogsAsync(ServiceTicket ticket, Customer customer, string? generatedPortalPassword)
    {
        var message = $"Przyjęto zgłoszenie {ticket.TicketCode}. Status startowy: sprzęt przyjęto do diagnozy.";
        var emailResult = EmailSendResult.Skipped("Klient nie ma ustawionego adresu email.");

        if (ticket.SendEmailNotification && !string.IsNullOrWhiteSpace(customer.Email))
        {
            var emailRequest = BuildReceptionEmail(ticket, customer, generatedPortalPassword);
            emailResult = await emailService.SendAsync(emailRequest);

            db.NotificationLogs.Add(new NotificationLog
            {
                ServiceTicketId = ticket.Id,
                Channel = "Email",
                Recipient = customer.Email,
                Message = BuildNotificationMessage("Przyjęcie zgłoszenia", emailResult),
                CreatedAt = DateTime.Now
            });
        }
        else if (!ticket.SendEmailNotification)
        {
            emailResult = EmailSendResult.Skipped("Wysyłka email jest wyłączona dla tego zgłoszenia.");
        }

        if (ticket.SendSmsNotification && !string.IsNullOrWhiteSpace(customer.PhoneNumber))
        {
            db.NotificationLogs.Add(new NotificationLog
            {
                ServiceTicketId = ticket.Id,
                Channel = "SMS",
                Recipient = customer.PhoneNumber,
                Message = message,
                CreatedAt = DateTime.Now
            });
        }

        return emailResult;
    }

    private EmailSendRequest BuildReceptionEmail(ServiceTicket ticket, Customer customer, string? generatedPortalPassword)
    {
        var portalUrl = GetClientPortalUrl();
        var accessories = GetAccessoriesSummary(ticket);
        var subject = $"Przyjęcie zgłoszenia {ticket.TicketCode}";
        var passwordText = string.IsNullOrWhiteSpace(generatedPortalPassword)
            ? "Użyj dotychczasowego hasła. Jeśli go nie pamiętasz, skontaktuj się z serwisem."
            : generatedPortalPassword;
        var textBody = $"""
            Dzień dobry,

            przyjęliśmy zgłoszenie serwisowe {ticket.TicketCode}.

            Dane zgłoszenia:
            Data przyjęcia: {ticket.ReceivedAt:dd.MM.yyyy}
            Sprzęt: {ticket.Brand} {ticket.Model}
            Numer seryjny: {ValueOrDash(ticket.SerialNumber)}
            Opis usterki: {ticket.IssueDescription}
            Akcesoria: {accessories}
            Planowany termin realizacji: {FormatDate(ticket.ExpectedCompletionDate)}

            Panel klienta:
            Link: {portalUrl}
            Login: {customer.PhoneNumber}
            Hasło: {passwordText}

            Termin realizacji może się zmienić po diagnozie lub ze względu na dostępność części. O ważnych zmianach poinformujemy.
            """;

        var htmlBody = $"""
            <h2>Przyjęcie zgłoszenia {Encode(ticket.TicketCode)}</h2>
            <p>Dzień dobry, przyjęliśmy zgłoszenie serwisowe.</p>
            <table cellpadding="6" cellspacing="0" style="border-collapse:collapse">
                <tr><td><strong>Data przyjęcia</strong></td><td>{ticket.ReceivedAt:dd.MM.yyyy}</td></tr>
                <tr><td><strong>Sprzęt</strong></td><td>{Encode($"{ticket.Brand} {ticket.Model}".Trim())}</td></tr>
                <tr><td><strong>Numer seryjny</strong></td><td>{Encode(ValueOrDash(ticket.SerialNumber))}</td></tr>
                <tr><td><strong>Opis usterki</strong></td><td>{Encode(ticket.IssueDescription)}</td></tr>
                <tr><td><strong>Akcesoria</strong></td><td>{Encode(accessories)}</td></tr>
                <tr><td><strong>Planowany termin realizacji</strong></td><td>{Encode(FormatDate(ticket.ExpectedCompletionDate))}</td></tr>
            </table>
            <h3>Panel klienta</h3>
            <p>Status zgłoszenia można sprawdzić pod adresem: <a href="{EncodeAttribute(portalUrl)}">{Encode(portalUrl)}</a></p>
            <p><strong>Login:</strong> {Encode(customer.PhoneNumber)}<br><strong>Hasło:</strong> {Encode(passwordText)}</p>
            <p>Termin realizacji może się zmienić po diagnozie lub ze względu na dostępność części. O ważnych zmianach poinformujemy.</p>
            """;

        return new EmailSendRequest(customer.Email ?? string.Empty, customer.PhoneNumber, subject, htmlBody, textBody);
    }

    private EmailSendRequest BuildClientNoteEmail(ServiceTicket ticket, Customer customer, string content, string author)
    {
        var portalUrl = GetClientPortalUrl();
        var subject = $"Aktualizacja zgłoszenia {ticket.TicketCode}";
        var textBody = $"""
            Dzień dobry,

            wiadomość serwisu do zgłoszenia {ticket.TicketCode} ({ticket.Brand} {ticket.Model}):

            {content}

            Panel klienta: {portalUrl}
            """;

        var htmlBody = $"""
            <h2>Aktualizacja zgłoszenia {Encode(ticket.TicketCode)}</h2>
            <p><strong>Sprzęt:</strong> {Encode($"{ticket.Brand} {ticket.Model}".Trim())}</p>
            <p><strong>Wiadomość od:</strong> {Encode(author)}</p>
            <div style="padding:12px 16px;border-left:4px solid #d91f32;background:#f8f8f8">
                {EncodeMultiline(content)}
            </div>
            <p>Status zgłoszenia można sprawdzić w panelu klienta: <a href="{EncodeAttribute(portalUrl)}">{Encode(portalUrl)}</a></p>
            """;

        return new EmailSendRequest(customer.Email ?? string.Empty, customer.PhoneNumber, subject, htmlBody, textBody);
    }

    private EmailSendRequest BuildPortalPasswordResetEmail(ServiceTicket ticket, Customer customer, string password)
    {
        var portalUrl = GetClientPortalUrl();
        var subject = "Nowe hasło do panelu klienta Mayday";
        var textBody = $"""
            Dzień dobry,

            hasło do panelu klienta zostało zresetowane.

            Panel klienta: {portalUrl}
            Login: {customer.PhoneNumber}
            Nowe hasło: {password}

            Wiadomość dotyczy zgłoszenia {ticket.TicketCode}.
            """;

        var htmlBody = $"""
            <h2>Nowe hasło do panelu klienta</h2>
            <p>Hasło do panelu klienta zostało zresetowane.</p>
            <p><strong>Panel klienta:</strong> <a href="{EncodeAttribute(portalUrl)}">{Encode(portalUrl)}</a></p>
            <p><strong>Login:</strong> {Encode(customer.PhoneNumber)}<br><strong>Nowe hasło:</strong> {Encode(password)}</p>
            <p>Wiadomość dotyczy zgłoszenia {Encode(ticket.TicketCode)}.</p>
            """;

        return new EmailSendRequest(customer.Email ?? string.Empty, customer.PhoneNumber, subject, htmlBody, textBody);
    }

    private EmailSendRequest BuildOnlineTicketInviteEmail(OnlineTicketInvite invite)
    {
        var formUrl = GetPublicUrl($"/online-ticket/{invite.Token}");
        var subject = "Formularz zgłoszenia serwisowego";
        var textBody = $"""
            Dzień dobry,

            poniżej znajduje się jednorazowy link do formularza zgłoszenia serwisowego:

            {formUrl}

            Link jest ważny do {invite.ExpiresAt:dd.MM.yyyy HH:mm} i można go wykorzystać tylko raz.
            """;

        var htmlBody = $"""
            <h2>Formularz zgłoszenia serwisowego</h2>
            <p>Dzień dobry, poniżej znajduje się jednorazowy link do formularza zgłoszenia serwisowego.</p>
            <p><a href="{EncodeAttribute(formUrl)}">Otwórz formularz zgłoszenia</a></p>
            <p>Link jest ważny do <strong>{invite.ExpiresAt:dd.MM.yyyy HH:mm}</strong> i można go wykorzystać tylko raz.</p>
            """;

        return new EmailSendRequest(invite.Email, invite.Email, subject, htmlBody, textBody);
    }

    private string GetClientPortalUrl()
    {
        return GetPublicUrl("/login-client");
    }

    private string GetPublicUrl(string path)
    {
        var currentUri = navigation.ToAbsoluteUri(navigation.Uri);
        var host = currentUri.Host;
        if (host.StartsWith("serwis.", StringComparison.OrdinalIgnoreCase))
        {
            host = host["serwis.".Length..];
        }

        var authority = currentUri.IsDefaultPort ? host : $"{host}:{currentUri.Port}";
        return $"{currentUri.Scheme}://{authority}{path}";
    }

    private static string BuildNotificationMessage(string label, EmailSendResult result)
    {
        var status = result.Sent ? "wysłano" : result.Attempted ? "błąd wysyłki" : "pominięto";
        return $"{label}: {status}. {result.Message}";
    }

    private static string GetPasswordResetMessage(EmailSendResult emailResult)
    {
        return emailResult.Sent
            ? "Zresetowano hasło klienta i wysłano nowe hasło e-mailem."
            : $"Zresetowano hasło klienta, ale e-mail nie został wysłany. {emailResult.Message}";
    }

    private static string FormatDate(DateTime? value) => value?.ToString("dd.MM.yyyy") ?? "-";

    private static string ValueOrDash(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "-" : value.Trim();

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string EncodeAttribute(string value) => WebUtility.HtmlEncode(value);

    private static string EncodeMultiline(string value) =>
        WebUtility.HtmlEncode(value).Replace("\r\n", "<br>").Replace("\n", "<br>");

    private static string GetAccessoriesSummary(ServiceTicket ticket)
    {
        var accessories = new List<string>();
        if ((ticket.Accessories & AccessoryFlags.Charger) == AccessoryFlags.Charger)
        {
            accessories.Add("Ładowarka");
        }

        if ((ticket.Accessories & AccessoryFlags.Case) == AccessoryFlags.Case)
        {
            accessories.Add("Case");
        }

        if ((ticket.Accessories & AccessoryFlags.Mouse) == AccessoryFlags.Mouse)
        {
            accessories.Add("Myszka");
        }

        if ((ticket.Accessories & AccessoryFlags.Bag) == AccessoryFlags.Bag)
        {
            accessories.Add("Torba");
        }

        if (!string.IsNullOrWhiteSpace(ticket.OtherAccessories))
        {
            accessories.Add(ticket.OtherAccessories.Trim());
        }

        return accessories.Count == 0 ? "-" : string.Join(", ", accessories);
    }

    private async Task SaveAttachmentsAsync(int ticketId, IReadOnlyList<IBrowserFile> files, bool visibleToClient, string uploadedBy)
    {
        if (files.Count == 0)
        {
            return;
        }

        var ticket = await db.ServiceTickets.AsNoTracking().FirstAsync(x => x.Id == ticketId);
        var root = Path.Combine(environment.WebRootPath, "uploads", "tickets", ticketId.ToString());
        Directory.CreateDirectory(root);
        var existingNames = await db.TicketAttachments
            .Where(x => x.ServiceTicketId == ticketId)
            .Select(x => x.OriginalFileName)
            .ToListAsync();

        foreach (var file in files)
        {
            var safeName = BuildNextAttachmentFileName(ticket.TicketCode, Path.GetExtension(file.Name), existingNames);
            var absolutePath = Path.Combine(root, safeName);

            await using var source = file.OpenReadStream(MaxAttachmentFileBytes);
            await using var target = File.Create(absolutePath);
            await source.CopyToAsync(target);

            db.TicketAttachments.Add(new TicketAttachment
            {
                ServiceTicketId = ticketId,
                OriginalFileName = safeName,
                StoredPath = $"/uploads/tickets/{ticketId}/{safeName}",
                IsVisibleToClient = visibleToClient,
                UploadedBy = uploadedBy,
                UploadedAt = DateTime.Now
            });

            existingNames.Add(safeName);
        }
    }

    private static string BuildNextAttachmentFileName(string ticketCode, string extension, List<string> existingNames)
    {
        var normalizedExtension = string.IsNullOrWhiteSpace(extension) ? ".jpg" : extension.ToLowerInvariant();
        var nextIndex = 1;
        while (true)
        {
            var candidate = $"{ticketCode}-{nextIndex}{normalizedExtension}";
            if (!existingNames.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                return candidate;
            }

            nextIndex++;
        }
    }

    private static void ValidateAttachments(IReadOnlyList<IBrowserFile> files)
    {
        if (files.Count > MaxAttachmentFiles)
        {
            throw new InvalidOperationException($"Możesz dodać maksymalnie {MaxAttachmentFiles} zdjęć naraz.");
        }

        foreach (var file in files)
        {
            if (file.Size > MaxAttachmentFileBytes)
            {
                throw new InvalidOperationException($"Plik {file.Name} jest za duży. Maksymalny rozmiar jednego pliku to 10 MB.");
            }

            var extension = Path.GetExtension(file.Name);
            if (string.IsNullOrWhiteSpace(extension) || !AcceptedImageExtensions.Contains(extension))
            {
                throw new InvalidOperationException($"Plik {file.Name} ma niedozwolony format. Dozwolone formaty: {AcceptedImageFileTypes}.");
            }
        }
    }
}
