using Microsoft.EntityFrameworkCore;

namespace PhoneBook;

internal class PhoneBookContext : DbContext
{
    public DbSet<Contact> Contacts { get; set; }

    public string DbPath { get; }

    //On context creation creates the db file in a new folder "PhoneBook" inside ./AppData/Local
    public PhoneBookContext()
    {
        var localFolder = Environment.SpecialFolder.LocalApplicationData;
        string basePath = Environment.GetFolderPath(localFolder);
        string dbFolder = Path.Join(basePath, "PhoneBook");

        Directory.CreateDirectory(dbFolder);

        DbPath = Path.Join(dbFolder, "phonebook.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");
}
