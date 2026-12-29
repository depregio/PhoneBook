using Microsoft.EntityFrameworkCore;
using PhoneBook;
using System.Reflection.Metadata;
using System.Text.RegularExpressions;
using static System.Runtime.InteropServices.JavaScript.JSType;

Console.WriteLine("Phone book v0.1");
using (var context = new PhoneBookContext())
{
    Console.WriteLine($"Database file at: {context.DbPath}\n");
}

bool isRunning = true;
ConsoleKeyInfo inputKey;                        //Next: write main methods (and note sql commands) -> error handling -> challenges -> readme
do
{
    Console.WriteLine("What would you like to do?");
    Console.WriteLine("Select an option by entering its number. Press Esc to exit the program.");

    Console.WriteLine("1) View your saved contacts");           //To add: work on multiple contacts at a time or through filters/search?
    Console.WriteLine("2) Add a contact to the phone book");    //To add: error handling: wrap each database action with try catch?
    Console.WriteLine("3) Modify an existing contact");                                 //Add a safety net around the menu loop?
    Console.WriteLine("4) Remove a contact");

    inputKey = Console.ReadKey(true);

    if (inputKey.Key == ConsoleKey.Escape)
        break;

    Console.WriteLine(inputKey.KeyChar + "\n");
    switch (inputKey.KeyChar)
    {
        case '1':
            //Check errors //Ask view all or select by category, then order by.
            List<Contact> queriedContacts = await QueryDatabaseAsync();
            PrintContacts(queriedContacts);
            break;

        case '2':
            //Check errors
            if (!TryEnterNewContact(out Contact newContact))
            {
                isRunning = false;
                continue;
            }
            await InsertNewContactAsync(newContact);
            break;

        case '3':
            //Method to select contact and get input (and check if number is the same as another contact?)
            //Method to update table row
            break;

        case '4':
            //Method to select contact and print info
            //Ask to confirm
            //Method to remove row from table
            break;

        default:
            Console.WriteLine("The key you pressed is not correct. Press a valid key.");
            break;
    }

} while (isRunning);

Console.WriteLine("Exiting program");

async Task<List<Contact>> QueryDatabaseAsync()
{
    using var context = new PhoneBookContext();

    var contactList = await context.Contacts
        .OrderBy(c => c.Name)
        .ToListAsync();

    return contactList;
}

void PrintContacts(List<Contact> contacts)
{
    if(contacts.Count == 0)
    {
        Console.WriteLine("No contacts found");
        return;
    }

    Console.WriteLine($"{"#",-4}{"Name",-20}{"Number",-15}{"Email",-30}");
    Console.WriteLine(new string('-', 69));
    for (int i = 0; i < contacts.Count; i++)
    {
        Console.WriteLine($"{i + 1,-4}" +
            $"{contacts[i].Name,-20}" +
            $"{contacts[i].Number,-15}" +
            $"{contacts[i].Email ?? "---",-30}");    //Check padding rules
    }
}
async Task InsertNewContactAsync(Contact newContact)
{
    using var context = new PhoneBookContext();

    context.Add(newContact);
    await context.SaveChangesAsync();
}

bool TryEnterNewContact(out Contact newContact)
{
    newContact = new Contact();
    string? newName;
    string? newNumber;
    string? newEmail;

    newName = ReadValidInputOrNull("Write the new contact name:", ValidateName);
    if (newName == null) 
        return false;

    newNumber = ReadValidInputOrNull("Write the new contact number:", ValidatePhoneNumber);
    if (newNumber == null)
        return false;

    newEmail = ReadValidInputOrNull("Write the new contact email (press Enter to skip):", ValidateEmail); //Enter or -?
    if (newEmail == null)   //Contact.Email is string? (can be stored as null), but this check is needed if input stream is canceled.
        return false;

    newContact.Name = newName;
    newContact.Number = newNumber;
    newContact.Email = newEmail.Length == 0 ? null : newEmail;

    return true;
}


//Input helpers
string? ReadValidInputOrNull(string userInstruction, Func<string, (bool, string)> validator)
{
    string? userInput;

    Console.WriteLine(userInstruction);     //Move inside loop if you want to repeat the input instruction at every mistake
    do
    {
        userInput = Console.ReadLine();

        if (userInput == null)
        {
            return null;
        }
        else
        {
            (bool isValid, string cleanInput) = validator(userInput); //Tuplets needed, can't use out parameter with Func
            if (isValid)
            {
                return cleanInput;
            }
        }
    } while (true);
}

(bool, string) ValidateEmail(string userInput)
{
    string cleanEmail = userInput.Trim();

    if (cleanEmail.Length == 0)     //Allows skipping. Checks other conditions if not skipped.
    {
        return (true, cleanEmail);
    }
    else
    {
        if (!Regex.IsMatch(cleanEmail, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            Console.WriteLine("Write a valid email.");
            return (false, cleanEmail);
        }
    }

    return (true, cleanEmail);
}

(bool, string) ValidateName(string userInput)
{
    string cleanName = userInput.Trim();

    if (!(cleanName.Length <= 50))
    {
        Console.WriteLine($"Name is too long (max 50 characters).");
        return (false, cleanName);
    }

    if (!(cleanName.Length != 0))
    {
        Console.WriteLine($"Write a name for your contact.");
        return (false, cleanName);
    }

    return (true, cleanName);
}

(bool, string) ValidatePhoneNumber(string userInput)
{
    string cleanNumber = userInput.Replace(" ", "").Replace("-", ""); //Allows user to write 555-555-5555 or 555 555 5555

    if (!cleanNumber.All(char.IsAsciiDigit))
    {
        Console.WriteLine("Only numbers, whitespaces and - are allowed.");
        return (false, cleanNumber);
    }

    if (!(cleanNumber.Length is >= 7 and <= 15))
    {
        Console.WriteLine("Number must be between 7 and 15 digits");
        return (false, cleanNumber);
    }

    return (true, cleanNumber);
}