using Domain.Constants;
using Domain.Entity;
using Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastucture.Data;

/// <summary>
/// Seed dữ liệu mẫu cho DEVELOPMENT (chạy khi DB chưa có company nào — idempotent).
/// Dùng DbContext riêng với tenant context cố định, đúng ca "seeder" ITenantScope mô tả;
/// không đi qua DI nên không dính write-guard TenantIsolationInterceptor.
/// Muốn seed lại: xoá data của DB (hoặc volume docker) rồi chạy lại app.
/// </summary>
public static class SampleDataSeeder
{
    public const string OwnerEmail = "owner@klaundry.local";
    public const string OwnerPassword = "Owner@12345";
    public const string EmployeeEmail = "nhanvien@klaundry.local";
    public const string EmployeePassword = "Employee@123";
    public const string CustomerEmail = "khachhang@klaundry.local";
    public const string CustomerPassword = "Customer@123";

    public static async Task EnsureSeededAsync(IConfiguration configuration, CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Thiếu connection string 'DefaultConnection'.");

        var options = new DbContextOptionsBuilder<LaundryDbContext>()
            .UseNpgsql(connStr)
            .Options;

        using (var check = new LaundryDbContext(options))
        {
            if (await check.Companies.AnyAsync(ct))
                return; // đã có dữ liệu (dùng thật hoặc seed rồi) — không đụng
        }

        var now = DateTime.UtcNow;
        var company = new Company
        {
            CompanyName = "Tiệm Giặt Sạch 24h",
            OwnerName = "Nguyễn Văn Chủ",
            Phone = "0909090909",
            SubscriptionStartDate = now.AddMonths(-6),
            Active = true
        };

        // Filter đọc theo CompanyId — truyền tenant context cố định cho DbContext này.
        using var db = new LaundryDbContext(options, new FixedTenantContext(company.Id));
        db.Companies.Add(company);
        await db.SaveChangesAsync(ct);

        var appCustomerPartner = await SeedUsersRolesAsync(db, company.Id, ct);
        var services = await SeedServicesAsync(db, company.Id, ct);
        var partners = (await SeedPartnersAsync(db, company.Id, ct)).Append(appCustomerPartner).ToArray();
        await SeedSequencesAsync(db, company.Id, partners.Length, ct);
        await SeedOrdersPaymentsAsync(db, company.Id, partners, services, ct);
    }

    // ── Users + roles + permission group ─────────────────────────────────────

    private static async Task<Partner> SeedUsersRolesAsync(LaundryDbContext db, Guid companyId, CancellationToken ct)
    {
        var hasher = new PasswordHasher<ApplicationUser>();
        var roles = db.Roles.ToDictionary(r => r.Name!, r => r.Id);

        var owner = NewUser(hasher, OwnerEmail, OwnerPassword, companyId, isUserRoot: true);
        var employee = NewUser(hasher, EmployeeEmail, EmployeePassword, companyId);
        // SĐT để đăng nhập bằng số điện thoại thay vì email
        owner.PhoneNumber = "0901234567";
        employee.PhoneNumber = "0903456789";
        var customerUser = NewUser(hasher, CustomerEmail, CustomerPassword, companyId);
        db.Users.AddRange(owner, employee, customerUser);
        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = owner.Id, RoleId = roles[Roles.UserRoot] },
            new IdentityUserRole<string> { UserId = employee.Id, RoleId = roles[Roles.Employee] },
            new IdentityUserRole<string> { UserId = customerUser.Id, RoleId = roles[Roles.Customer] });

        var group = new PermissionGroup
        {
            Name = "Nhân viên lễ tân",
            Description = "Nhận đơn, xem dịch vụ",
            CompanyId = companyId,
            Permissions = new PermissionList { Items = Roles.Permissions.EmployeePermissions.ToList() },
            Active = true
        };
        group.EmployeePermissionGroups.Add(new EmployeePermissionGroup
        {
            EmployeeId = employee.Id,
            PermissionGroupId = group.Id
        });
        db.PermissionGroups.Add(group);

        await db.SaveChangesAsync(ct);

        // Gán user khách hàng vào Partner (2 bước vì FK vòng Partner.UserId ↔ ApplicationUser.PartnerId)
        var partner = new Partner
        {
            Name = "Khách Hàng App",
            NameNoSign = string.Empty,
            Ref = "KH0005",
            Phone = "0900000005",
            IsCustomer = true,
            Active = true,
            CompanyId = companyId,
            UserId = customerUser.Id,
            Address = "12 Nguyễn Huệ, Q.1"
        };
        db.Partners.Add(partner);
        customerUser.PartnerId = partner.Id;
        await db.SaveChangesAsync(ct);
        return partner;
    }

    private static ApplicationUser NewUser(
        PasswordHasher<ApplicationUser> hasher, string email, string password, Guid companyId, bool isUserRoot = false)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            Active = true,
            IsUserRoot = isUserRoot,
            CompanyId = companyId,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        return user;
    }

    // ── Dịch vụ ───────────────────────────────────────────────────────────────

    private static async Task<Service[]> SeedServicesAsync(LaundryDbContext db, Guid companyId, CancellationToken ct)
    {
        // Seed loại dịch vụ mặc định (người dùng CRUD thêm sau).
        var categories = ServiceDefaults.DefaultCategories.ToDictionary(
            name => name,
            name => new ServiceCategory { Name = name, CompanyId = companyId, Active = true });
        db.Set<ServiceCategory>().AddRange(categories.Values);
        await db.SaveChangesAsync(ct);

        Service New(string name, string code, decimal price, string unit, bool byWeight, string desc,
            decimal? minWeight = null, decimal? minPrice = null, string? categoryName = null) => new()
        {
            Name = name,
            DefaultCode = code,
            UnitPrice = price,
            UnitOfMeasure = unit,
            IsWeightBased = byWeight,
            MinimumWeight = minWeight,
            MinimumPrice = minPrice,
            Description = desc,
            Active = true,
            CompanyId = companyId,
            CategoryId = categoryName != null ? categories[categoryName].Id : null
        };

        var services = new[]
        {
            New("Giặt sấy thường", "GS", 25000, "kg", true, "Giặt và sấy khô, tính theo kg", 1, 25000, "Giặt"),
            New("Giặt chăn mền", "CM", 60000, "cái", false, "Giặt chăn, mền, gối độn", categoryName: "Giặt"),
            New("Hấp ủi", "HU", 20000, "cái", false, "Hấp ủi quần áo dày", categoryName: "Hấp ủi"),
            New("Giặt giày", "GG", 50000, "đôi", false, "Giặt sneaker, giày da", categoryName: "Giặt"),
            New("Giặt khô vest", "VK", 80000, "bộ", false, "Giặt khô đồ vest, comple", categoryName: "Giặt")
        };
        db.Set<Service>().AddRange(services);
        await db.SaveChangesAsync(ct);
        return services;
    }

    // ── Khách hàng ────────────────────────────────────────────────────────────

    private static async Task<Partner[]> SeedPartnersAsync(LaundryDbContext db, Guid companyId, CancellationToken ct)
    {
        var data = new (string Name, string Phone, string Address)[]
        {
            ("Nguyễn Văn An", "0901234567", "25 Lê Lợi, Q.1"),
            ("Trần Thị Bích", "0912345678", "10 Trần Hưng Đạo, Q.5"),
            ("Lê Hoàng Cường", "0987654321", "88 Nguyễn Trãi, Q.10"),
            ("Phạm Minh Dung", "0938111222", "5 Pasteur, Q.3")
        };

        var partners = data.Select((d, i) => new Partner
        {
            Name = d.Name,
            NameNoSign = string.Empty,
            Ref = $"KH000{i + 1}",
            Phone = d.Phone,
            IsCustomer = true,
            Active = true,
            CompanyId = companyId,
            Address = d.Address
        }).ToArray();
        db.Partners.AddRange(partners);
        await db.SaveChangesAsync(ct);
        return partners;
    }

    // ── Sequences ─────────────────────────────────────────────────────────────

    private static async Task SeedSequencesAsync(LaundryDbContext db, Guid companyId, int orderCount, CancellationToken ct)
    {
        db.IRSequences.AddRange(
            new IRSequence { Code = "Order", CompanyId = companyId, Prefix = "DH", Padding = 5, NumberNext = orderCount + 2 },
            new IRSequence { Code = "Payment", CompanyId = companyId, Prefix = "PT", Padding = 5, NumberNext = 3 });
        await db.SaveChangesAsync(ct);
    }

    // ── Đơn hàng + thanh toán ─────────────────────────────────────────────────

    private static async Task SeedOrdersPaymentsAsync(
        LaundryDbContext db, Guid companyId, Partner[] partners, Service[] services, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var gs = services[0]; // Giặt sấy theo kg
        var cm = services[1];
        var hu = services[2];
        var gg = services[3];
        var vk = services[4];

        OrderItem Item(Service s, decimal qty, float kg = 0)
        {
            var total = s.UnitPrice * qty;
            return new OrderItem(s.Id, s.Name, s.UnitPrice, qty, s.UnitOfMeasure, total, s.IsWeightBased, kg)
            {
                CompanyId = companyId
            };
        }

        Order NewOrder(int seq, Partner p, string status, string notes, int daysAgo, params OrderItem[] items)
        {
            var created = now.AddDays(-daysAgo);
            var order = new Order(
                code: $"DH{seq.ToString().PadLeft(5, '0')}",
                partnerId: p.Id,
                addressText: p.Address,
                requestedPickupTime: null,
                receivedTime: created,
                status: status,
                paymentStatus: PaymentStatus.Unpaid,
                notes: notes)
            {
                CompanyId = companyId
            };
            foreach (var item in items)
                order.AddItem(item);
            db.Entry(order).Property(o => o.DateCreated).CurrentValue = created;
            db.Entry(order).Property(o => o.LastUpdated).CurrentValue = created;
            db.Orders.Add(order);
            return order;
        }

        var o1 = NewOrder(1, partners[0], OrderStatus.Received, "Đồ trắng, giặt riêng", 0, Item(gs, 3, 3), Item(hu, 2));
        var o2 = NewOrder(2, partners[1], OrderStatus.Processing, null!, 1, Item(cm, 1));
        var o3 = NewOrder(3, partners[2], OrderStatus.Completed, "Gọi khi xong", 2, Item(gg, 2));
        var o4 = NewOrder(4, partners[3], OrderStatus.Delivered, null!, 3, Item(vk, 1), Item(gs, 2, 2));
        var o5 = NewOrder(5, partners[4], OrderStatus.Delivered, "Khách app", 4, Item(cm, 2));
        NewOrder(6, partners[0], OrderStatus.Received, "Gấp riêng", 0, Item(gs, 5, 5));
        await db.SaveChangesAsync(ct);

        // Thanh toán: o4 trả đủ (tiền mặt), o5 trả một phần (chuyển khoản)
        Payment NewPayment(int seq, Partner p, decimal amount, string method, int daysAgo, string? note)
        {
            var payment = new Payment
            {
                PaymentCode = $"PT{seq.ToString().PadLeft(5, '0')}",
                CompanyId = companyId,
                PartnerId = p.Id,
                Amount = amount,
                PaymentMethod = method,
                PaymentDate = now.AddDays(-daysAgo),
                Note = note
            };
            db.Payments.Add(payment);
            return payment;
        }

        var p4 = NewPayment(1, partners[3], o4.TotalPrice, "Tiền mặt", 3, null!);
        var p5 = NewPayment(2, partners[4], 50000, "Chuyển khoản", 4, "Khách app cọc trước");
        o4.ApplyPayment(p4, o4.TotalPrice);
        o5.ApplyPayment(p5, 50000);
        foreach (var po in new[] { o4, o5 }.SelectMany(o => o.PaymentOrders))
            po.CompanyId = companyId;

        await db.SaveChangesAsync(ct);
    }

    private sealed class FixedTenantContext(Guid companyId) : ITenantContext
    {
        public Guid? CompanyId { get; } = companyId;
    }
}
