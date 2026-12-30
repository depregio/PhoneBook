namespace PhoneBook;

internal class Contact
{
    public int ContactId { get; set; }
    public string Name { get; set; }    //[MaxLength(50)]?
    public string Number { get; set; }
    public string? Email { get; set; }
}