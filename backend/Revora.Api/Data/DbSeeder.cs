using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Revora.Domain.Entities;
using Revora.Infrastructure.Persistence;

namespace Revora.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(RevoraDbContext db)
    {
        // run only once: if plans exist, the database is already seeded
        if (await db.Plans.AnyAsync()) return;

        await using var tx = await db.Database.BeginTransactionAsync();

        // ---------- shared rulebook ----------
        var serviq = new Module { ModuleName = "SERVIQ", Description = "Customer support and ticketing" };
        var cashflow = new Module { ModuleName = "CASHFLOW AI", Description = "Invoices, payments and cash-flow intelligence" };
        db.Modules.AddRange(serviq, cashflow);

        var starter = new Plan { PlanName = "Starter", Prc = 29, BillingPeriod = "Monthly" };
        var growth = new Plan { PlanName = "Growth", Prc = 79, BillingPeriod = "Monthly" };
        var enterprise = new Plan { PlanName = "Enterprise", Prc = 199, BillingPeriod = "Monthly" };
        db.Plans.AddRange(starter, growth, enterprise);

        var adminRole = new Role { RoleName = "Tenant Admin", Description = "Manages the company account" };
        var supportRole = new Role { RoleName = "Support Agent", Description = "Handles customers and tickets" };
        var financeRole = new Role { RoleName = "Finance Agent", Description = "Handles invoices and payments" };
        var managerRole = new Role { RoleName = "Manager", Description = "Views reports and follows up" };
        db.Roles.AddRange(adminRole, supportRole, financeRole, managerRole);

        var manageUsers = new Permission { PermissionName = "ManageUsers", Description = "Create and edit users" };
        var manageCustomers = new Permission { PermissionName = "ManageCustomers", Description = "Create and edit customers" };
        var manageTickets = new Permission { PermissionName = "ManageTickets", Description = "Create and update tickets" };
        var manageInvoices = new Permission { PermissionName = "ManageInvoices", Description = "Create and issue invoices" };
        var recordPayments = new Permission { PermissionName = "RecordPayments", Description = "Record and cancel payments" };
        var viewReports = new Permission { PermissionName = "ViewReports", Description = "See dashboards and predictions" };
        db.Permissions.AddRange(manageUsers, manageCustomers, manageTickets, manageInvoices, recordPayments, viewReports);

        await db.SaveChangesAsync();   // now every row above has its generated id

        // ---------- links in the rulebook ----------
        db.PlanModules.AddRange(
            new PlanModule { PlanId = starter.PlanId, ModuleId = serviq.ModuleId },
            new PlanModule { PlanId = growth.PlanId, ModuleId = serviq.ModuleId },
            new PlanModule { PlanId = growth.PlanId, ModuleId = cashflow.ModuleId },
            new PlanModule { PlanId = enterprise.PlanId, ModuleId = serviq.ModuleId },
            new PlanModule { PlanId = enterprise.PlanId, ModuleId = cashflow.ModuleId });

        void Grant(Role role, params Permission[] permissions)
        {
            foreach (var p in permissions)
                db.RolePermissions.Add(new RolePermission { RoleId = role.RoleId, PermissionId = p.PermissionId });
        }

        Grant(adminRole, manageUsers, manageCustomers, manageTickets, manageInvoices, recordPayments, viewReports);
        Grant(supportRole, manageCustomers, manageTickets);
        Grant(financeRole, manageInvoices, recordPayments, viewReports);
        Grant(managerRole, manageTickets, viewReports);

        // ---------- one demo company ----------
        var tenant = new Tenant { CompanyName = "Demo Company", CompanyEmail = "admin@demo.com" };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        db.Subscriptions.Add(new Subscription
        {
            TenantId = tenant.TenantId,
            PlanId = growth.PlanId,
            StartDate = DateTime.UtcNow
        });

        db.TenantModules.AddRange(
            new TenantModule { TenantId = tenant.TenantId, ModuleId = serviq.ModuleId },
            new TenantModule { TenantId = tenant.TenantId, ModuleId = cashflow.ModuleId });

        var admin = new User
        {
            TenantId = tenant.TenantId,
            FullName = "Demo Admin",
            Email = "admin@demo.com"
        };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, "Admin123!");
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = admin.UserId, RoleId = adminRole.RoleId });
        await db.SaveChangesAsync();

        await tx.CommitAsync();
    }

    public static async Task SeedSecondTenantAsync(RevoraDbContext db)
    {
        if (await db.Tenants.AnyAsync(t => t.CompanyEmail == "admin@other.com")) return;

        var growth = await db.Plans.FirstAsync(p => p.PlanName == "Growth");
        var serviq = await db.Modules.FirstAsync(m => m.ModuleName == "SERVIQ");
        var adminRole = await db.Roles.FirstAsync(r => r.RoleName == "Tenant Admin");

        var tenant = new Tenant { CompanyName = "Other Company", CompanyEmail = "admin@other.com" };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        db.Subscriptions.Add(new Subscription { TenantId = tenant.TenantId, PlanId = growth.PlanId, StartDate = DateTime.UtcNow });
        db.TenantModules.Add(new TenantModule { TenantId = tenant.TenantId, ModuleId = serviq.ModuleId });

        var user = new User { TenantId = tenant.TenantId, FullName = "Other Admin", Email = "admin@other.com" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "Admin123!");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = user.UserId, RoleId = adminRole.RoleId });
        await db.SaveChangesAsync();
    }
}