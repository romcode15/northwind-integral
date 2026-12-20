using Microsoft.EntityFrameworkCore;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Data;

public partial class NorthwindContext
{
    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();
}
