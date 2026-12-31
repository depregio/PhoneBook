using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using PhoneBook;
using System.Collections;
using System.Reflection.Metadata;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Xml;
using static System.Runtime.InteropServices.JavaScript.JSType;

Console.WriteLine("Phone book v0.1");
using (var context = new PhoneBookContext())
{
    Console.WriteLine($"Database file at: {context.DbPath}\n");
}

bool isRunning = true;
string? userInput;  //name this
ConsoleKeyInfo inputKey;                        //Next: write main methods (and note sql commands) -> error handling -> challenges -> readme
do
{
    Console.WriteLine("What would you like to do?");
    Console.WriteLine("Select an option by entering its number. Press Esc to exit the program.");

    Console.WriteLine("1) View your saved contacts");           //To add: work on multiple contacts at a time or through filters/search?
    Console.WriteLine("2) Add a contact to the phone book");    //To add: error handling: wrap each database action with try catch?
    Console.WriteLine("3) Modify an existing contact");                                 //Add a safety net around the menu loop?
    Console.WriteLine("4) Remove a contact");                   //Need to adjust output text to make it more readable and consistent.

    inputKey = Console.ReadKey(true);

    if (inputKey.Key == ConsoleKey.Escape)  //Change to readvalidornull with menu validator, remember to change menu text
        break;

    Console.WriteLine(inputKey.KeyChar + "\n");
    switch (inputKey.KeyChar)
    {
        case '1':
            //Check errors //Ask view all or select by category, then order by (or add filters and searches?).
            _ = await LoadAndPrintAllContactsAsync();
            break;

        case '2':
            //Check errors
            if (!TryEnterNewContact(out Contact newContact))
            {
                isRunning = false;
                continue;
            }
            await InsertNewContactAsync(newContact);
            //Has been created.
            break;

        case '3':
            //Check errors
            List<Contact> modifiableContacts = await LoadAndPrintAllContactsAsync();

            if (!TryModifyContact(modifiableContacts, out Contact? modifiedContact))
            {
                isRunning = false;
                continue;
            }
            
            if(modifiedContact != null)
            {
                await UpdateContactAsync(modifiedContact);
            }
            break;

        case '4':
            //Check errors
            Console.WriteLine("Here's the list of your contacts:");
            List<Contact> removableContacts = await LoadAndPrintAllContactsAsync();

            if (!TryChooseDeletingContact(removableContacts, out Contact? chosenContact))
            {
                isRunning = false;
                continue;
            }

            if(chosenContact != null)
                await DeleteContactAsync(chosenContact);

            Console.WriteLine("The contact has been deleted");
            break;

        default:
            Console.WriteLine("The key you pressed is not correct. Press a valid key.");
            break;
    }

} while (isRunning);

Console.WriteLine("Exiting program");

bool TryChooseDeletingContact (List<Contact> removableContacts, out Contact? chosenContact)
{
    chosenContact = null;

    if (!TrySelectContact(removableContacts, out Contact? toConfirmContact))
        return false;

    if (toConfirmContact == null)    //If user stops looking for contact or contact list is empty
        return true;

    Console.WriteLine("The following contact will be deleted:");
    PrintSingleContact(toConfirmContact);

    userInput = ReadValidInputOrNull(
        "Are you sure?\nSelect an option by entering its number and pressing Enter\n1) Yes\n2) No",
        rawInput => ValidateMenuSelection(rawInput, totalOptions: 2));
    if (userInput == null)
        return false;

    if (userInput == "2")       //If user change their mind
        return true;

    chosenContact = toConfirmContact;

    return true;
}

async Task DeleteContactAsync (Contact chosenContact)
{
    using var context = new PhoneBookContext();

    context.Remove(chosenContact);

    await context.SaveChangesAsync();
}

async Task UpdateContactAsync (Contact updatedContact)
{
    using var context = new PhoneBookContext();

    Contact currentContact = await context.Contacts
    .Where(c => c.ContactId == updatedContact.ContactId)
    .FirstAsync();

    currentContact.Name = updatedContact.Name;
    currentContact.Number = updatedContact.Number;

    if (updatedContact.Email!.Length == 0)  //Never null if ran after ReadValidOrNull
        currentContact.Email = null;
    else
        currentContact.Email = updatedContact.Email;

    await context.SaveChangesAsync();

    Console.WriteLine("Contact updated:");
    PrintSingleContact(currentContact);
}

bool TrySelectContact (List<Contact> contacts, out Contact? selectedContact)
{
    List<Contact> possibleContacts = new List<Contact>();
    selectedContact = null;
    string? userInput;

    if (contacts.Count == 0)
    {
        return true;
    }

    do
    {
        userInput = ReadValidInputOrNull(
            "Select a contact by entering its list number, name, or phone number, and pressing Enter.",
            ValidateContactSelection);
        if (userInput == null)
            return false;

        possibleContacts = FindContacts(userInput, contacts);
        if (possibleContacts.Count == 0)
        {
            Console.WriteLine($"Contact not found for {userInput}");

            userInput = ReadValidInputOrNull(  //userInput and reuse same variable
                "Try again?\nSelect an option by entering its number and pressing Enter\n1) Yes\n2) No",
                rawInput => ValidateMenuSelection(rawInput, totalOptions: 2));
            if (userInput == null)
                return false;

            if (userInput == "2")   //Lets the user go back to main menu. Assuming they wanted to change a contact they thought they added.
                return true;
        }
        else
        {
            break;
        }

    } while (true);

    if (possibleContacts.Count > 1)
    {
        Console.WriteLine("Multiple contacts found:");  //ChooseOneContact
        PrintContacts(possibleContacts);

        string? selectionListInput = ReadValidInputOrNull(
            "Select the contact you wish to change by entering its list number and pressing Enter",
            rawInput => ValidateMenuSelection(rawInput, possibleContacts.Count));
        if (selectionListInput == null)
            return false;

        selectedContact = possibleContacts[int.Parse(selectionListInput)];
    }
    else
    {
        selectedContact = possibleContacts[0];
    }

    return true;
}

string CleanPhoneNumber(string input) => input.Replace(" ", "").Replace("-", "");   //Allows user to write 555-555-5555 or 555 555 5555
List<Contact> FindContacts(string userInput, List<Contact> contacts)
{
    List<Contact> foundContacts = new List<Contact>();

    string positionSelector = userInput.Trim();
    string nameSelector = userInput.Trim();
    string phoneNumberSelector = CleanPhoneNumber(userInput);
    bool isPosition = int.TryParse(positionSelector, out int position);

    return contacts
        .Where((c, i) =>
            (isPosition && position == i + 1)
            || c.Number == phoneNumberSelector
            || c.Name.Equals(nameSelector, StringComparison.OrdinalIgnoreCase))
        .ToList();
}

bool TryModifyContact(List<Contact> contacts, out Contact? modifiedContact)
{
    modifiedContact = null;
    bool isBeingChanged = true;

    if (!TrySelectContact(contacts, out Contact? selectedContact))
        return false;

    if (selectedContact == null)    //Lets the user go back to main menu. Assuming they wanted to change a contact they thought they added or contact list is empty.
        return true;

    Console.WriteLine("Contact selected:");

    do
    {
        PrintSingleContact(selectedContact);
        Console.WriteLine("What would you like to change?");
        Console.WriteLine("1) Name");
        Console.WriteLine("2) Phone number");
        Console.WriteLine("3) Email");
        Console.WriteLine("4) Nothing else");

        string? selectionMenuInput = ReadValidInputOrNull(  //userInput and reuse same variable
                "Select an option by entering its number and pressing Enter",
                rawInput => ValidateMenuSelection(rawInput, totalOptions: 4));
        if (selectionMenuInput == null)
            return false;

        switch (int.Parse(selectionMenuInput))
        {
            case 1:
                string? newName = ReadValidInputOrNull("Write the new name:", ValidateName);
                if (newName == null)
                    return false;

                selectedContact.Name = newName;
                break;

            case 2:
                string? newNumber = ReadValidInputOrNull("Write the new phone number:", ValidatePhoneNumber);
                if (newNumber == null)
                    return false;

                selectedContact.Number = newNumber;
                break;

            case 3:
                string? newEmail = ReadValidInputOrNull("Write the new email. Press only Enter to remove it", ValidateEmail);
                if (newEmail == null)
                    return false;

                selectedContact.Email = newEmail;
                break;

            case 4:
                isBeingChanged = false;
                break;
        }
    } while (isBeingChanged);

    modifiedContact = selectedContact;

    return true;
}

void PrintSingleContact (Contact contact)
{
    Console.WriteLine($"{"Name:",-8}{contact.Name}");
    Console.WriteLine($"{"Number:",-8}{contact.Number}");
    Console.WriteLine($"{"Email:",-8}{contact.Email ?? "---"}");
}

(bool, string) ValidateMenuSelection(string userInput, int totalOptions)    //SelectOR to SelectION
{
    string cleanInput = userInput.Trim();

    if (int.TryParse(cleanInput, out int selectionPosition ))
    {
        if (selectionPosition >= 1 && selectionPosition <= totalOptions)
        {
            return (true, selectionPosition.ToString());    //With this 1 = 01 = 001 ...
        }
        else
        {
            Console.WriteLine("Entered selection does not exist.");
            return (false, cleanInput);
        }
    }
    else
    {
        Console.WriteLine($"Enter a number to select your option.");
        return (false, cleanInput);
    }
}

(bool, string) ValidateContactSelection(string userInput)
{
    string cleanInput = userInput.Trim();

    if (!(cleanInput.Length != 0))
    {
        Console.WriteLine($"Enter a list number, name, or phone number.");
        return (false, cleanInput);
    }

    return (true, userInput);   //Returning raw input, handling all the "cleaning" for comparison in one place: TryFindContact
}

async Task<List<Contact>> LoadAndPrintAllContactsAsync() //This really needed? Just 2 calls to different methods. Was made to have different lists on main menu, maybe not needed.
{
    List<Contact> queriedContacts = await QueryAllContactsAsync();
    PrintContacts(queriedContacts);
    return queriedContacts;
}

async Task<List<Contact>> QueryAllContactsAsync()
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
        Console.WriteLine("Contact list is empty.");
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

    newEmail = ReadValidInputOrNull("Write the new contact email (press Enter to skip):", ValidateEmail);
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
    string cleanNumber = CleanPhoneNumber(userInput);

    if (!cleanNumber.All(char.IsAsciiDigit))
    {
        Console.WriteLine("Only numbers, whitespaces and - are allowed for phone numbers.");
        return (false, cleanNumber);
    }

    if (!(cleanNumber.Length is >= 7 and <= 15))
    {
        Console.WriteLine("Phone numbers must be between 7 and 15 digits");
        return (false, cleanNumber);
    }

    return (true, cleanNumber);
}