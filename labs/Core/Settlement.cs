namespace labs.Core;

public record Settlement(int Id, string Name, string Region, int Population)
{
    public override string ToString() => $"{Name} ({Region})";
}
