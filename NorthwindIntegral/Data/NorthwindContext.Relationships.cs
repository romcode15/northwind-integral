using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Data;

public partial class NorthwindContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new EmailNotificationConfiguration());
        modelBuilder.Entity<Employee>()
            .HasMany(e => e.Territories).WithMany(t => t.Employees)
            .UsingEntity<EmployeeTerritory>(
                right => right.HasOne(et => et.Territory).WithMany()
                    .HasForeignKey(et => et.TerritoryId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("fk_employee_territories_territories"),
                left => left.HasOne(et => et.Employee).WithMany()
                    .HasForeignKey(et => et.EmployeeId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("fk_employee_territories_employees"));
    }
}
