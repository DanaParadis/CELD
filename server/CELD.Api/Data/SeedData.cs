
using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace CELD.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        if (!environment.IsDevelopment()
            && !environment.IsEnvironment("Testing")
            && !environment.IsEnvironment("SqlServerTesting"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CeldDbContext>();

        if (!await db.EquipmentItems.AnyAsync())
        {
            db.EquipmentItems.AddRange(CreateDemoEquipmentItems());
            await db.SaveChangesAsync();
        }

        var passwordHasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<Account>>();

        await EnsureAccountAsync(
            db,
            passwordHasher,
            configuration,
            "student1",
            "Student One",
            AccountRoles.Student,
            "CELD_SEED_STUDENT1_PASSWORD");

        await EnsureAccountAsync(
            db,
            passwordHasher,
            configuration,
            "student2",
            "Student Two",
            AccountRoles.Student,
            "CELD_SEED_STUDENT2_PASSWORD");

        await EnsureAccountAsync(
            db,
            passwordHasher,
            configuration,
            "staff1",
            "Lending Staff",
            AccountRoles.Staff,
            "CELD_SEED_STAFF_PASSWORD");
    }

    internal static async Task<bool> BootstrapDemoDataAsync(
        CeldDbContext db,
        IPasswordHasher<Account> passwordHasher,
        string student1Password,
        string student2Password,
        string staffPassword,
        CancellationToken cancellationToken)
    {
        var passwords = new[]
        {
            student1Password,
            student2Password,
            staffPassword
        };

        if (passwords.Any(password => password.Length is < 12 or > 128)
            || passwords.Distinct(StringComparer.Ordinal).Count() != passwords.Length)
        {
            throw new ArgumentException(
                "Bootstrap passwords must be distinct and between 12 and 128 characters.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        if (await db.Accounts.AnyAsync(cancellationToken)
            || await db.EquipmentItems.AnyAsync(cancellationToken)
            || await db.Reservations.AnyAsync(cancellationToken)
            || await db.HistoryEvents.AnyAsync(cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        db.EquipmentItems.AddRange(CreateDemoEquipmentItems());

        db.Accounts.AddRange(
            CreateAccount(
                "student1",
                "Student One",
                AccountRoles.Student,
                student1Password,
                passwordHasher),
            CreateAccount(
                "student2",
                "Student Two",
                AccountRoles.Student,
                student2Password,
                passwordHasher),
            CreateAccount(
                "staff1",
                "Lending Staff",
                AccountRoles.Staff,
                staffPassword,
                passwordHasher));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private static EquipmentItem[] CreateDemoEquipmentItems() =>
    [
        new EquipmentItem
        {
            AssetCode = "CELD-001",
            Name = "Dell Latitude Laptop",
            Category = "Computers",
            Description = "Portable laptop for academic work."
        },
        new EquipmentItem
        {
            AssetCode = "CELD-002",
            Name = "HP ProBook Laptop",
            Category = "Computers",
            Description = "Portable laptop for coursework."
        },
        new EquipmentItem
        {
            AssetCode = "CELD-003",
            Name = "Logitech Wireless Mouse",
            Category = "Accessories",
            Description = "Wireless mouse for campus use."
        },
        new EquipmentItem
        {
            AssetCode = "CELD-004",
            Name = "Mechanical Keyboard",
            Category = "Accessories",
            Description = "External keyboard for a workstation."
        },
        new EquipmentItem
        {
            AssetCode = "CELD-005",
            Name = "Dell External Monitor",
            Category = "Monitors",
            Description = "External display for academic work."
        },
        new EquipmentItem
        {
            AssetCode = "CELD-006",
            Name = "Samsung Tablet",
            Category = "Tablets",
            Description = "Portable tablet for campus activities."
        }
    ];

    private static Account CreateAccount(
        string username,
        string displayName,
        string role,
        string password,
        IPasswordHasher<Account> passwordHasher)
    {
        var account = new Account
        {
            Username = username,
            DisplayName = displayName,
            PasswordHash = string.Empty,
            Role = role
        };

        account.PasswordHash = passwordHasher.HashPassword(account, password);

        return account;
    }

    private static async Task EnsureAccountAsync(
        CeldDbContext db,
        IPasswordHasher<Account> passwordHasher,
        IConfiguration configuration,
        string username,
        string displayName,
        string role,
        string passwordKey)
    {
        var existingAccount = await db.Accounts.SingleOrDefaultAsync(
            account => account.Username == username);

        var password = configuration[passwordKey];

        if (existingAccount is not null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            ValidatePassword(password, passwordKey);

            existingAccount.PasswordHash =
                passwordHasher.HashPassword(existingAccount, password);

            await db.SaveChangesAsync();
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"Set {passwordKey} before starting CELD for the first time.");
        }

        ValidatePassword(password, passwordKey);

        db.Accounts.Add(CreateAccount(
            username,
            displayName,
            role,
            password,
            passwordHasher));

        await db.SaveChangesAsync();
    }

    private static void ValidatePassword(
        string password,
        string passwordKey)
    {
        if (password.Length < 6)
        {
            throw new InvalidOperationException(
                $"{passwordKey} must contain at least 6 characters.");
        }
    }
}
