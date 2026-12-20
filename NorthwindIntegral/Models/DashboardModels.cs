using NorthwindIntegral.Security;

namespace NorthwindIntegral.Models;

public sealed record DashboardModule(AppModule Module, int Total);
public sealed record DashboardPage(string Profile, IReadOnlyList<DashboardModule> Modules);
