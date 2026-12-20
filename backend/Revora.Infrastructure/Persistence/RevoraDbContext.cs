using Microsoft.EntityFrameworkCore;
using Revora.Application.Common;
using Revora.Domain.Common;
using Revora.Domain.Entities;

namespace Revora.Infrastructure.Persistence;

public class RevoraDbContext : DbContext
{
    private readonly ICurrentTenant _currentTenant;
    public RevoraDbContext(DbContextOptions<RevoraDbContext> options, ICurrentTenant currentTenant)
        : base(options)
    {
        _currentTenant = currentTenant;
    }

    private int CurrentTenantId => _currentTenant.TenantId;

    // ---------- Platform ----------
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<PlanModule> PlanModules => Set<PlanModule>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // ---------- SERVIQ ----------
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<Interaction> Interactions => Set<Interaction>();

    // ---------- CASHFLOW AI ----------
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();

    // ---------- Shared intelligence ----------
    public DbSet<TimelineEvent> TimelineEvents => Set<TimelineEvent>();
    public DbSet<Alert> Alerts => Set<Alert>();

    // ---------- AI predictions ----------
    public DbSet<PaymentRiskPrediction> PaymentRiskPredictions => Set<PaymentRiskPrediction>();
    public DbSet<ChurnPrediction> ChurnPredictions => Set<ChurnPrediction>();
    public DbSet<CashFlowForecast> CashFlowForecasts => Set<CashFlowForecast>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });
        modelBuilder.Entity<PlanModule>().HasKey(x => new { x.PlanId, x.ModuleId });
        modelBuilder.Entity<TenantModule>().HasKey(x => new { x.TenantId, x.ModuleId });
        modelBuilder.Entity<Invoice>().HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
        
        // tenant filter on every class wearing the ITenantOwned badge
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantOwned).IsAssignableFrom(entityType.ClrType))
            {
                typeof(RevoraDbContext)
                    .GetMethod(nameof(ApplyTenantFilter),
    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(this, new object[] { modelBuilder });
            }
        }
        ConfigureRelationships(modelBuilder);

        // never delete child rows silently when a parent is deleted
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private void ApplyTenantFilter<T>(ModelBuilder modelBuilder) where T : class, ITenantOwned
    {
        modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<T>().HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // enums stored as readable text ("Open") instead of numbers (0)
        configurationBuilder.Properties<Enum>().HaveConversion<String>();
        
        // money = decimal(18,2), as in your Business Rules Sheet (M1)
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }
    private static void ConfigureRelationships(ModelBuilder modelBuilder)
{
    // Subscriptions / modules
    modelBuilder.Entity<Subscription>().HasOne<Plan>().WithMany().HasForeignKey(x => x.PlanId);
    modelBuilder.Entity<PlanModule>().HasOne<Plan>().WithMany().HasForeignKey(x => x.PlanId);
    modelBuilder.Entity<PlanModule>().HasOne<Module>().WithMany().HasForeignKey(x => x.ModuleId);
    modelBuilder.Entity<TenantModule>().HasOne<Module>().WithMany().HasForeignKey(x => x.ModuleId);
    modelBuilder.Entity<TenantModule>().HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId);

    // Users / roles / permissions
    modelBuilder.Entity<UserRole>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    modelBuilder.Entity<UserRole>().HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId);
    modelBuilder.Entity<RolePermission>().HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId);
    modelBuilder.Entity<RolePermission>().HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId);
    modelBuilder.Entity<AuditLog>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);

    // SERVIQ
    modelBuilder.Entity<SupportTicket>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
    modelBuilder.Entity<SupportTicket>().HasOne<User>().WithMany().HasForeignKey(x => x.CreatedBy);
    modelBuilder.Entity<SupportTicket>().HasOne<User>().WithMany().HasForeignKey(x => x.AssignedTo);
    modelBuilder.Entity<Interaction>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
    modelBuilder.Entity<Interaction>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);

    // CASHFLOW AI
    modelBuilder.Entity<Invoice>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
    modelBuilder.Entity<Payment>().HasOne<User>().WithMany().HasForeignKey(x => x.RecordedBy);

    // Shared intelligence
    modelBuilder.Entity<TimelineEvent>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
    modelBuilder.Entity<TimelineEvent>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    modelBuilder.Entity<Alert>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
    modelBuilder.Entity<Alert>().HasOne<SupportTicket>().WithMany().HasForeignKey(x => x.TicketId);
    modelBuilder.Entity<Alert>().HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId);

    // AI predictions
    modelBuilder.Entity<PaymentRiskPrediction>().HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId);
    modelBuilder.Entity<ChurnPrediction>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
}
}