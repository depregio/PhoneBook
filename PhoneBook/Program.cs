using PhoneBook;

Console.WriteLine("Phone book v0.1");

PhoneBookContext context = new PhoneBookContext();
Console.WriteLine($"Database file at: {context.DbPath}\n");

ConsoleKeyInfo inputKey;                        //Next: install nuget packages -> populate db
do                                              //-> write main methods (and note sql commands) -> error handling -> challenges -> readme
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
            //Method to query db
            //Method to print the query
            break;

        case '2':
            //Method to get input (and verify if contact with same number or name already exists?)
            //Method to add contact as a table row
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
            Console.WriteLine("The key you pressed is not correct. Press a valid key");
            break;
    }

} while (true);

Console.WriteLine("Exiting program");