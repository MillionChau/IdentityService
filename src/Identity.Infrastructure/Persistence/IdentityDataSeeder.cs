using Identity.Application.Common.Interfaces;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Persistence;

/// <summary>
/// Tùy chọn seed dữ liệu Identity.
/// - Development (mặc định): seed đủ 4 user test (admin, chautantan, postman_user, moderator).
/// - Production (Seed__TestUsers=false): chỉ seed Role/RBAC + 1 tài khoản admin,
///   mật khẩu lấy từ biến môi trường Seed__AdminPassword (bỏ qua nếu không cấu hình).
/// </summary>
public sealed class IdentitySeedOptions
{
    public bool SeedTestUsers { get; set; } = true;
    public string AdminUserName { get; set; } = "admin";
    public string AdminEmail { get; set; } = "admin@devradar.io";
    public string? AdminPassword { get; set; }
}

public static class IdentityDataSeeder
{
    public static async Task SeedAsync(IdentityDbContext context, IPasswordHasher passwordHasher, ILogger logger, IdentitySeedOptions? options = null)
    {
        options ??= new IdentitySeedOptions();
        try
        {
            // 1. Roles (5 nhóm người dùng theo tài liệu RBAC: Admin, Moderator, GithubDeveloper, Member, Guest)
            var adminRoleId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var modRoleId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var memberRoleId = Guid.Parse("33333333-3333-3333-3333-333333333333");
            var githubDevRoleId = Guid.Parse("44444444-4444-4444-4444-444444444444");
            var guestRoleId = Guid.Parse("55555555-5555-5555-5555-555555555555");

            var defaultRoles = new List<Role>
            {
                new()
                {
                    Id = adminRoleId,
                    Name = "Admin",
                    Description = "Quản trị viên tối cao: quản lý người dùng, phân quyền RBAC, TechZone, Tech Reports và GitHub Crawler",
                    IsDefault = false,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = modRoleId,
                    Name = "Moderator",
                    Description = "Người kiểm duyệt nội dung: xử lý báo cáo vi phạm, ẩn/khôi phục bài viết và bình luận",
                    IsDefault = false,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = githubDevRoleId,
                    Name = "GithubDeveloper",
                    Description = "Lập trình viên GitHub: kế thừa Member và đồng bộ repository, Radar Chart 5 trục năng lực",
                    IsDefault = false,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = memberRoleId,
                    Name = "Member",
                    Description = "Thành viên cộng đồng đã xác thực: viết bài, bình luận, thích, bookmark, báo cáo và hỏi đáp AI",
                    IsDefault = true,
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = guestRoleId,
                    Name = "Guest",
                    Description = "Khách vãng lai chưa đăng nhập: chỉ xem nội dung công khai, Tech Dashboard và Bảng xếp hạng",
                    IsDefault = false,
                    CreatedAt = DateTime.UtcNow
                }
            };

            var existingRoleNames = await context.Roles.Select(r => r.Name.ToLower()).ToListAsync();
            var missingRoles = defaultRoles
                .Where(r => !existingRoleNames.Contains(r.Name.ToLower()))
                .ToList();

            if (missingRoles.Count > 0)
            {
                logger.LogInformation("Seeding missing RBAC roles: {Roles}", string.Join(", ", missingRoles.Select(r => r.Name)));
                await context.Roles.AddRangeAsync(missingRoles);
                await context.SaveChangesAsync();
            }

            // 2. Users
            var adminUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var devUserId = Guid.Parse("00000000-0000-0000-0000-000000000002");
            var postmanUserId = Guid.Parse("00000000-0000-0000-0000-000000000003");
            var modUserId = Guid.Parse("00000000-0000-0000-0000-000000000004");

            if (!options.SeedTestUsers)
            {
                await SeedProductionAdminAsync(context, passwordHasher, logger, options, adminUserId, adminRoleId);
            }
            else if (!await context.Users.AnyAsync(u => u.Email == "admin@devradar.io" || u.UserName == "admin"))
            {
                logger.LogInformation("Seeding default users (admin, chautantan, postman_user, moderator)...");

                var defaultPasswordHash = passwordHasher.HashPassword("Password123!@#");

                var adminUser = new User
                {
                    Id = adminUserId,
                    UserName = "admin",
                    Email = "admin@devradar.io",
                    FirstName = "System",
                    LastName = "Administrator",
                    FullName = "System Administrator",
                    AvatarUrl = "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?w=100&h=100&fit=crop&crop=faces",
                    Status = UserStatus.Active,
                    PrimaryProvider = AuthProvider.Local,
                    PasswordHash = defaultPasswordHash,
                    CreatedAt = DateTime.UtcNow
                };

                var devUser = new User
                {
                    Id = devUserId,
                    UserName = "chautantan",
                    Email = "chautantan@devradar.io",
                    FirstName = "Tấn",
                    LastName = "Châu Hoàng",
                    FullName = "Châu Hoàng Tấn",
                    AvatarUrl = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=100&h=100&fit=crop&crop=faces",
                    Address = "Ho Chi Minh City, Vietnam",
                    PhoneNumber = "0901234567",
                    Status = UserStatus.Active,
                    PrimaryProvider = AuthProvider.Local,
                    PasswordHash = defaultPasswordHash,
                    CreatedAt = DateTime.UtcNow
                };

                var postmanUser = new User
                {
                    Id = postmanUserId,
                    UserName = "postman_user",
                    Email = "postman@devradar.io",
                    FirstName = "Postman",
                    LastName = "Tester",
                    FullName = "Postman Tester",
                    Status = UserStatus.Active,
                    PrimaryProvider = AuthProvider.Local,
                    PasswordHash = defaultPasswordHash,
                    CreatedAt = DateTime.UtcNow
                };

                var modUser = new User
                {
                    Id = modUserId,
                    UserName = "moderator",
                    Email = "moderator@devradar.io",
                    FirstName = "Mod",
                    LastName = "DevRadar",
                    FullName = "DevRadar Moderator",
                    AvatarUrl = "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?w=100&h=100&fit=crop&crop=faces",
                    Status = UserStatus.Active,
                    PrimaryProvider = AuthProvider.Local,
                    PasswordHash = defaultPasswordHash,
                    CreatedAt = DateTime.UtcNow
                };

                await context.Users.AddRangeAsync(adminUser, devUser, postmanUser, modUser);
                await context.SaveChangesAsync();

                // Assign User Roles
                var userRoles = new List<UserRole>
                {
                    new() { UserId = adminUserId, RoleId = adminRoleId, CreatedAt = DateTime.UtcNow },
                    new() { UserId = devUserId, RoleId = memberRoleId, CreatedAt = DateTime.UtcNow },
                    new() { UserId = postmanUserId, RoleId = adminRoleId, CreatedAt = DateTime.UtcNow },
                    new() { UserId = modUserId, RoleId = modRoleId, CreatedAt = DateTime.UtcNow }
                };

                await context.UserRoles.AddRangeAsync(userRoles);

                // Add Privacy Settings
                var privacySettings = new List<UserPrivacySetting>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        UserId = adminUserId,
                        IsProfilePublic = true,
                        ShowEmail = true,
                        ShowPhoneNumber = false,
                        ShowGitHubStats = true,
                        ShowActivityStats = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        UserId = devUserId,
                        IsProfilePublic = true,
                        ShowEmail = true,
                        ShowPhoneNumber = false,
                        ShowGitHubStats = true,
                        ShowActivityStats = true,
                        CreatedAt = DateTime.UtcNow
                    },
                    new()
                    {
                        Id = Guid.NewGuid(),
                        UserId = postmanUserId,
                        IsProfilePublic = true,
                        ShowEmail = true,
                        ShowPhoneNumber = false,
                        ShowGitHubStats = true,
                        ShowActivityStats = true,
                        CreatedAt = DateTime.UtcNow
                    }
                };

                await context.UserPrivacySettings.AddRangeAsync(privacySettings);
                await context.SaveChangesAsync();

                logger.LogInformation("Successfully seeded default identity users and privacy settings.");
            }

            // 3. Seed RBAC Menus (3 Phân hệ quản trị + Phân hệ Mạng xã hội SocialMedia) & Child Actions (Permissions) & RolePermissions
            await SeedRbacMenusAndPermissionsAsync(context, adminRoleId, modRoleId, logger);
            await SeedSocialMediaModuleAsync(context, adminRoleId, modRoleId, memberRoleId, githubDevRoleId, guestRoleId, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error while seeding default Identity data.");
        }
    }

    /// <summary>
    /// Production: chỉ tạo duy nhất tài khoản Admin với mật khẩu cấu hình từ biến môi trường.
    /// </summary>
    private static async Task SeedProductionAdminAsync(
        IdentityDbContext context,
        IPasswordHasher passwordHasher,
        ILogger logger,
        IdentitySeedOptions options,
        Guid adminUserId,
        Guid adminRoleId)
    {
        var adminEmail = options.AdminEmail.Trim();
        var adminUserName = options.AdminUserName.Trim();

        if (await context.Users.AnyAsync(u => u.Email == adminEmail || u.UserName == adminUserName || u.Id == adminUserId))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.AdminPassword) || options.AdminPassword.Length < 12)
        {
            logger.LogWarning("Production seed: bỏ qua tạo tài khoản admin vì Seed__AdminPassword trống hoặc ngắn hơn 12 ký tự.");
            return;
        }

        logger.LogInformation("Production seed: tạo tài khoản admin {Email} (không seed user test).", adminEmail);

        await context.Users.AddAsync(new User
        {
            Id = adminUserId,
            UserName = adminUserName,
            Email = adminEmail,
            FirstName = "System",
            LastName = "Administrator",
            FullName = "System Administrator",
            Status = UserStatus.Active,
            PrimaryProvider = AuthProvider.Local,
            PasswordHash = passwordHasher.HashPassword(options.AdminPassword),
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        await context.UserRoles.AddAsync(new UserRole { UserId = adminUserId, RoleId = adminRoleId, CreatedAt = DateTime.UtcNow });
        await context.UserPrivacySettings.AddAsync(new UserPrivacySetting
        {
            Id = Guid.NewGuid(),
            UserId = adminUserId,
            IsProfilePublic = true,
            ShowEmail = false,
            ShowPhoneNumber = false,
            ShowGitHubStats = true,
            ShowActivityStats = true,
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private static async Task SeedRbacMenusAndPermissionsAsync(
        IdentityDbContext context,
        Guid adminRoleId,
        Guid modRoleId,
        ILogger logger)
    {
        if (await context.Menus.AnyAsync())
        {
            // Đảm bảo Dashboard thống kê (SYS_DASHBOARD) được bổ sung nếu DB đã seed trước đó
            if (!await context.Menus.AnyAsync(m => m.Code == "SYS_DASHBOARD"))
            {
                var sysRoot = await context.Menus.FirstOrDefaultAsync(m => m.Code == "MOD_SYSTEM");
                if (sysRoot != null)
                {
                    var dashMenuId = Guid.Parse("a2000000-0000-0000-0000-000000000010");
                    var dashPermId = Guid.NewGuid();
                    await context.Menus.AddAsync(new Menu
                    {
                        Id = dashMenuId,
                        ParentId = sysRoot.Id,
                        Code = "SYS_DASHBOARD",
                        Name = "Dashboard thống kê",
                        Path = "/admin/dashboard",
                        Icon = "barChart",
                        Order = 0,
                        RequiredPermission = "SYS_DASHBOARD.VIEW",
                        IsActive = true
                    });
                    await context.Permissions.AddAsync(new Permission
                    {
                        Id = dashPermId,
                        Code = "SYS_DASHBOARD.VIEW",
                        Name = "Xem Dashboard thống kê",
                        Description = "Dashboard thống kê - Xem tổng quan hệ thống",
                        Module = "SYS_DASHBOARD",
                        MenuId = dashMenuId,
                        Type = PermissionType.Role
                    });
                    await context.RolePermissions.AddAsync(new RolePermission
                    {
                        RoleId = adminRoleId,
                        PermissionId = dashPermId
                    });
                    await context.SaveChangesAsync();
                }
            }
            return;
        }

        logger.LogInformation("Seeding RBAC 3-module Menus & Actions...");

        // 3 Phân hệ cha
        var modUsersId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
        var modSystemId = Guid.Parse("a2000000-0000-0000-0000-000000000001");
        var modContentId = Guid.Parse("a3000000-0000-0000-0000-000000000001");

        var menus = new List<Menu>
        {
            new() { Id = modUsersId, Code = "MOD_USERS", Name = "Quản trị người dùng", Icon = "users", Order = 1, IsActive = true },
            new() { Id = modSystemId, Code = "MOD_SYSTEM", Name = "Quản trị hệ thống", Icon = "server", Order = 2, IsActive = true },
            new() { Id = modContentId, Code = "MOD_CONTENT", Name = "Quản trị bài viết", Icon = "fileText", Order = 3, IsActive = true },
        };

        var childSpecs = new (Guid Id, Guid ParentId, string Code, string Name, string Path, string Icon, int Order, (string ActionCode, string ActionName)[] Actions)[]
        {
            // Phân hệ 1: Quản trị người dùng
            (Guid.Parse("a1000000-0000-0000-0000-000000000011"), modUsersId, "USER_GROUPS", "Nhóm người dùng", "/admin/roles", "shield", 1,
                new[] { ("VIEW", "Xem danh sách"), ("CREATE", "Thêm nhóm"), ("UPDATE", "Sửa nhóm"), ("DELETE", "Xóa nhóm") }),
            (Guid.Parse("a1000000-0000-0000-0000-000000000012"), modUsersId, "USER_FUNCTIONS", "Chức năng người dùng", "/admin/functions", "layers", 2,
                new[] { ("VIEW", "Xem chức năng"), ("CREATE", "Thêm chức năng"), ("UPDATE", "Sửa chức năng"), ("DELETE", "Xóa chức năng"), ("ASSIGN", "Phân quyền nhóm") }),
            (Guid.Parse("a1000000-0000-0000-0000-000000000013"), modUsersId, "USER_ACTIONS", "Thao tác người dùng", "/admin/actions", "sliders", 3,
                new[] { ("VIEW", "Xem thao tác"), ("CREATE", "Thêm thao tác"), ("UPDATE", "Sửa thao tác"), ("DELETE", "Xóa thao tác") }),
            (Guid.Parse("a1000000-0000-0000-0000-000000000014"), modUsersId, "USER_LIST", "Người dùng", "/admin/users", "user", 4,
                new[] { ("VIEW", "Xem người dùng"), ("ASSIGN_ROLE", "Phân quyền vai trò"), ("LOCK", "Khóa / Mở khóa"), ("DELETE", "Xóa người dùng") }),
            (Guid.Parse("a1000000-0000-0000-0000-000000000015"), modUsersId, "USER_ACTIVITY_LOGS", "Nhật ký hoạt động", "/admin/activity-logs", "activity", 5,
                new[] { ("VIEW", "Xem nhật ký"), ("EXPORT", "Xuất nhật ký") }),

            // Phân hệ 2: Quản trị hệ thống
            (Guid.Parse("a2000000-0000-0000-0000-000000000010"), modSystemId, "SYS_DASHBOARD", "Dashboard thống kê", "/admin/dashboard", "barChart", 0,
                new[] { ("VIEW", "Xem Dashboard thống kê") }),
            (Guid.Parse("a2000000-0000-0000-0000-000000000011"), modSystemId, "SYS_SERVICES", "Quản trị Services", "/admin/services", "terminal", 1,
                new[] { ("VIEW", "Xem tình trạng Services"), ("LOGS", "Xem log Services") }),
            (Guid.Parse("a2000000-0000-0000-0000-000000000012"), modSystemId, "SYS_CRAWLER", "Quản trị GitHub Crawler", "/admin/crawler", "cpu", 2,
                new[] { ("VIEW", "Xem Crawler"), ("CONFIG", "Cấu hình Crawler"), ("TRIGGER", "Kích hoạt cào"), ("STOP", "Dừng phiên cào") }),

            // Phân hệ 3: Quản trị bài viết
            (Guid.Parse("a3000000-0000-0000-0000-000000000011"), modContentId, "CONTENT_TECHZONES", "Quản lý TechZone", "/admin/techzones", "layers", 1,
                new[] { ("VIEW", "Xem TechZone"), ("CREATE", "Tạo TechZone"), ("UPDATE", "Sửa TechZone"), ("DELETE", "Xóa TechZone") }),
            (Guid.Parse("a3000000-0000-0000-0000-000000000012"), modContentId, "CONTENT_POSTS", "Quản lý nội dung", "/admin/posts", "fileText", 2,
                new[] { ("VIEW", "Xem bài viết & bình luận"), ("HIDE", "Ẩn nội dung"), ("RESTORE", "Khôi phục nội dung"), ("DELETE", "Xóa vĩnh viễn") }),
            (Guid.Parse("a3000000-0000-0000-0000-000000000013"), modContentId, "CONTENT_TECH_REPORTS", "Quản lý báo cáo công nghệ", "/admin/tech-reports", "barChart", 3,
                new[] { ("VIEW", "Xem báo cáo"), ("CREATE", "Tạo báo cáo"), ("PUBLISH", "Xuất bản / Ẩn"), ("DELETE", "Xóa báo cáo") }),
            (Guid.Parse("a3000000-0000-0000-0000-000000000014"), modContentId, "CONTENT_USER_REPORTS", "Quản lý báo cáo người dùng", "/admin/reports", "shield", 4,
                new[] { ("VIEW", "Xem hàng chờ báo cáo"), ("REVIEW", "Duyệt / Bác bỏ báo cáo") })
        };

        var permissions = new List<Permission>();
        var rolePermissions = new List<RolePermission>();

        foreach (var spec in childSpecs)
        {
            menus.Add(new Menu
            {
                Id = spec.Id,
                ParentId = spec.ParentId,
                Code = spec.Code,
                Name = spec.Name,
                Path = spec.Path,
                Icon = spec.Icon,
                Order = spec.Order,
                RequiredPermission = $"{spec.Code}.VIEW",
                IsActive = true
            });

            foreach (var (actionCode, actionName) in spec.Actions)
            {
                var permId = Guid.NewGuid();
                var fullCode = $"{spec.Code}.{actionCode}";
                permissions.Add(new Permission
                {
                    Id = permId,
                    Code = fullCode,
                    Name = actionName,
                    Description = $"{spec.Name} - {actionName}",
                    Module = spec.Code,
                    MenuId = spec.Id,
                    Type = PermissionType.Role
                });

                // Admin có toàn bộ quyền
                rolePermissions.Add(new RolePermission { RoleId = adminRoleId, PermissionId = permId });

                // Moderator có quyền kiểm duyệt nội dung (trừ DELETE vĩnh viễn) và xử lý báo cáo người dùng
                var isModAllowed = (spec.Code == "CONTENT_POSTS" && actionCode != "DELETE")
                    || spec.Code == "CONTENT_USER_REPORTS";
                if (isModAllowed)
                {
                    rolePermissions.Add(new RolePermission { RoleId = modRoleId, PermissionId = permId });
                }
            }
        }

        await context.Menus.AddRangeAsync(menus);
        await context.Permissions.AddRangeAsync(permissions);
        await context.RolePermissions.AddRangeAsync(rolePermissions);
        await context.SaveChangesAsync();
    }

    private static async Task SeedSocialMediaModuleAsync(
        IdentityDbContext context,
        Guid adminRoleId,
        Guid modRoleId,
        Guid memberRoleId,
        Guid githubDevRoleId,
        Guid guestRoleId,
        ILogger logger)
    {
        if (await context.Menus.AnyAsync(m => m.Code == "MOD_SOCIAL"))
        {
            return;
        }

        logger.LogInformation("Seeding RBAC SocialMedia Module (MOD_SOCIAL) & Actions...");

        var modSocialId = Guid.Parse("a4000000-0000-0000-0000-000000000001");
        var menus = new List<Menu>
        {
            new() { Id = modSocialId, Code = "MOD_SOCIAL", Name = "Mạng xã hội & Cộng đồng (SocialMedia)", Icon = "compass", Order = 4, IsActive = true }
        };

        var socialSpecs = new (Guid Id, string Code, string Name, string Path, string Icon, int Order, (string ActionCode, string ActionName)[] Actions)[]
        {
            (Guid.Parse("a4000000-0000-0000-0000-000000000011"), "SOCIAL_NEWSFEED", "Bảng tin & Khám phá", "/", "home", 1,
                new[] { ("VIEW", "Xem bảng tin & bài viết"), ("SHARE", "Chia sẻ bài viết") }),
            (Guid.Parse("a4000000-0000-0000-0000-000000000012"), "SOCIAL_POSTS", "Soạn thảo & Bài viết cá nhân", "/editor/new", "edit", 2,
                new[] { ("CREATE", "Đăng bài viết mới"), ("UPDATE", "Sửa bài viết của mình"), ("DELETE", "Xóa bài viết của mình") }),
            (Guid.Parse("a4000000-0000-0000-0000-000000000013"), "SOCIAL_INTERACTION", "Tương tác cộng đồng", "/posts", "heart", 3,
                new[] { ("LIKE", "Thích bài viết / bình luận"), ("COMMENT", "Bình luận & phản hồi"), ("BOOKMARK", "Lưu Bookmark"), ("FOLLOW", "Theo dõi tác giả"), ("REPORT", "Báo cáo vi phạm") }),
            (Guid.Parse("a4000000-0000-0000-0000-000000000014"), "SOCIAL_ANALYTICS", "Phân tích GitHub & Tech Dashboard", "/dashboard", "radar", 4,
                new[] { ("VIEW", "Xem Tech Dashboard & Repo Health"), ("GITHUB_SYNC", "Đồng bộ GitHub & Radar 5 trục"), ("COMPARE", "So sánh năng lực công nghệ") }),
            (Guid.Parse("a4000000-0000-0000-0000-000000000015"), "SOCIAL_AI", "Trợ lý AI & Tóm tắt", "/ai", "cpu", 5,
                new[] { ("CHAT", "Hỏi đáp kỹ thuật AI"), ("SUMMARIZE", "AI tóm tắt & giải thích biểu đồ") }),
            (Guid.Parse("a4000000-0000-0000-0000-000000000016"), "SOCIAL_PROFILE", "Hồ sơ cá nhân & Thông báo", "/profile/me", "user", 6,
                new[] { ("VIEW_PROFILE", "Xem hồ sơ công khai"), ("UPDATE_PROFILE", "Cập nhật hồ sơ & riêng tư"), ("NOTIFICATIONS", "Nhận & quản lý thông báo") })
        };

        var guestPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SOCIAL_NEWSFEED.VIEW", "SOCIAL_NEWSFEED.SHARE", "SOCIAL_ANALYTICS.VIEW", "SOCIAL_PROFILE.VIEW_PROFILE"
        };
        var githubOnlyPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SOCIAL_ANALYTICS.GITHUB_SYNC", "SOCIAL_AI.SUMMARIZE"
        };

        var permissions = new List<Permission>();
        var rolePermissions = new List<RolePermission>();

        foreach (var spec in socialSpecs)
        {
            menus.Add(new Menu
            {
                Id = spec.Id,
                ParentId = modSocialId,
                Code = spec.Code,
                Name = spec.Name,
                Path = spec.Path,
                Icon = spec.Icon,
                Order = spec.Order,
                RequiredPermission = $"{spec.Code}.VIEW",
                IsActive = true
            });

            foreach (var (actionCode, actionName) in spec.Actions)
            {
                var permId = Guid.NewGuid();
                var fullCode = $"{spec.Code}.{actionCode}";
                permissions.Add(new Permission
                {
                    Id = permId,
                    Code = fullCode,
                    Name = actionName,
                    Description = $"{spec.Name} - {actionName}",
                    Module = spec.Code,
                    MenuId = spec.Id,
                    Type = PermissionType.Role
                });

                // Admin & GithubDeveloper có toàn bộ quyền SocialMedia
                rolePermissions.Add(new RolePermission { RoleId = adminRoleId, PermissionId = permId });
                rolePermissions.Add(new RolePermission { RoleId = githubDevRoleId, PermissionId = permId });

                // Member & Moderator có toàn bộ quyền SocialMedia trừ các quyền đặc thù GitHub Developer
                if (!githubOnlyPerms.Contains(fullCode))
                {
                    rolePermissions.Add(new RolePermission { RoleId = memberRoleId, PermissionId = permId });
                    rolePermissions.Add(new RolePermission { RoleId = modRoleId, PermissionId = permId });
                }

                // Guest chỉ có các quyền xem công khai
                if (guestPerms.Contains(fullCode))
                {
                    rolePermissions.Add(new RolePermission { RoleId = guestRoleId, PermissionId = permId });
                }
            }
        }

        await context.Menus.AddRangeAsync(menus);
        await context.Permissions.AddRangeAsync(permissions);
        await context.RolePermissions.AddRangeAsync(rolePermissions);
        await context.SaveChangesAsync();
    }
}
