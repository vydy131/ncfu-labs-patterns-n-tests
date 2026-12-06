namespace labs.Core;

public record Category(int Id, string Name)
{
    public override string ToString() => Name;
}
