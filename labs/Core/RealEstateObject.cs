namespace labs.Core;

public class RealEstateObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public Category Category { get; set; } = null!;
    public Settlement Settlement { get; set; } = null!;
    public string Address { get; set; } = string.Empty;
    public double Area { get; set; }
    public decimal Price { get; set; }
    public int Rooms { get; set; }
    public ObjectStatus Status { get; set; } = ObjectStatus.Draft;

    public override string ToString() =>
        $"{Title} | {Category.Name} | {Settlement.Name} | {Address} | {Area:F1} м² | {Rooms} комн. | {Price:N0} ₽ | {Status}";
}
