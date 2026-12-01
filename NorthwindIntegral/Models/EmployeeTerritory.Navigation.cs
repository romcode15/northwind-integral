namespace NorthwindIntegral.Models;

public partial class EmployeeTerritory
{
    public virtual Employee Employee { get; set; } = null!;
    public virtual Territory Territory { get; set; } = null!;
}
