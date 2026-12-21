using Microsoft.EntityFrameworkCore;

namespace PhoneBook;

internal class PhoneBookContext : DbContext
{
    public DbSet<Contact> Contacts { get; set; }

    public string DbPath { get; }

    //Builds the db path in AppData/Local/PhoneBook and makes sure that folder exists.
    public PhoneBookContext()
    {
        var localFolder = Environment.SpecialFolder.LocalApplicationData;
        string basePath = Environment.GetFolderPath(localFolder);
        string dbFolder = Path.Join(basePath, "PhoneBook");

        Directory.CreateDirectory(dbFolder);

        DbPath = Path.Join(dbFolder, "phonebook.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options
            .UseSqlite($"Data Source={DbPath}")
            .UseSeeding((context, _) =>
            {
                if (!context.Set<Contact>().Any())  //Check to seed only if empty.
                {
                    context.Set<Contact>().AddRange(CreateSeedContacts());
                    context.SaveChanges();
                }
            })
            .UseAsyncSeeding(async (context, _, cancellationToken) =>
            {
                if (!await context.Set<Contact>().AnyAsync(cancellationToken))  //Check to seed only if empty.
                {
                    context.Set<Contact>().AddRange(CreateSeedContacts());
                    await context.SaveChangesAsync(cancellationToken);
                }
            });

    private Contact[] CreateSeedContacts() =>
    [
        new Contact { Name = "Oliver Smith",   Number = "555010101", Email = "oliver.smith@example.com" },
        new Contact { Name = "Amelia Jones",   Number = "555010202", Email = "amelia.jones@example.com" },
        new Contact { Name = "Harry Taylor",   Number = "555010303", },
        new Contact { Name = "Isla Brown",     Number = "555010404", Email = "isla.brown@example.com" },
        new Contact { Name = "George Wilson",  Number = "555010505", Email = "george.wilson@example.com" },
        new Contact { Name = "Emily Davies",   Number = "555010606", },
        new Contact { Name = "Jack Evans",     Number = "555010707", Email = "jack.evans@example.com" },
        new Contact { Name = "Sophie Thomas",  Number = "555010808", Email = "sophie.thomas@example.com" },
        new Contact { Name = "Noah Johnson",   Number = "555010909", },
        new Contact { Name = "Grace Roberts",  Number = "555011010", Email = "grace.roberts@example.com" }
    ];
}

