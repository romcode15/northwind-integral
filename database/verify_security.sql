-- Read-only evidence. Does not select passwords, keys, recovery codes, HTML bodies or tokens.
SELECT "MigrationId" FROM "__IdentityMigrationsHistory" ORDER BY "MigrationId";
SELECT "MigrationId" FROM "__NotificationMigrationsHistory" ORDER BY "MigrationId";

SELECT "Id", "EmailConfirmed", "TwoFactorEnabled", "LockoutEnabled"
FROM "AspNetUsers" ORDER BY "Id";

SELECT "LoginProvider", "UserId" FROM "AspNetUserLogins" ORDER BY "UserId";

SELECT ur."UserId", r."Name" AS role
FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
ORDER BY ur."UserId", r."Name";

-- All four profiles, including those without assigned accounts.
SELECT r."Name", count(ur."UserId") AS assigned_users
FROM "AspNetRoles" r LEFT JOIN "AspNetUserRoles" ur ON ur."RoleId" = r."Id"
GROUP BY r."Name" ORDER BY r."Name";

SELECT n."Id", n."OrderId", n."Kind", n."Status", n."AttemptCount",
       n."CreatedAtUtc", n."SentAtUtc", n."LastError",
       EXISTS(SELECT 1 FROM orders o WHERE o.order_id = n."OrderId") AS order_exists
FROM "EmailNotifications" n ORDER BY n."CreatedAtUtc" DESC LIMIT 100;
