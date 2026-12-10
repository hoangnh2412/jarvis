using Microsoft.AspNetCore.Mvc;
using Moq;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Api.Controllers;
using Platform.Orgs.Api.Models;
using Platform.Orgs.Models;
using Platform.Orgs.Services;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

namespace UnitTest.Org;

/// <summary>
/// Unit tests cho <see cref="AppOrgController"/> write endpoints (ORG-AC-026..034).
/// IOrgManager dùng ambient tenant (ICurrentTenant) — scope check implicit.
/// </summary>
public sealed class AppOrgControllerTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OrgX = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static OrgDescriptor MakeOrg(
        Guid? id = null,
        Guid? tenantId = null,
        string code = "org1",
        string name = "Org 1",
        CatalogLockLevel lockLevel = CatalogLockLevel.None,
        CatalogLockLevel effectiveLockLevel = CatalogLockLevel.None)
        => new()
        {
            Id = id ?? OrgX,
            TenantId = tenantId ?? TenantA,
            Code = code,
            Name = name,
            LockLevel = lockLevel,
            EffectiveLockLevel = effectiveLockLevel,
        };

    #region CreateAsync

    [Fact(DisplayName = "AC-026: tạo Org trong ambient tenant → 200, trả descriptor")]
    public async Task Create_in_ambient_tenant_returns_ok()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.CreateAsync(It.IsAny<CreateOrgInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeOrg(code: "new", name: "New Org"));

        var controller = new AppOrgController(manager.Object);

        var result = await controller.CreateAsync(new CreateOrgAppHttpRequest
        {
            Code = "new",
            Name = "New Org",
            InitialAdmin = new CatalogAdminAccountInput { Username = "admin", Password = "P@ss1" },
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
        manager.Verify(m => m.CreateAsync(
            It.Is<CreateOrgInput>(i => i.Code == "new" && i.Name == "New Org"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "AC-026: tạo Org kèm admin — host có adminProvisioner → trả org + initialAdmin")]
    public async Task Create_with_provisioner_returns_org_and_admin()
    {
        var created = MakeOrg(code: "prov", name: "Provisioned");
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.CreateAsync(It.IsAny<CreateOrgInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        var provisioner = new Mock<IPlatformCatalogAdminProvisioner>();
        provisioner.Setup(p => p.ProvisionOrgAdminAsync(
                TenantA, OrgX, It.IsAny<CatalogAdminAccountInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogAdminProvisionResult { UserId = Guid.NewGuid(), Username = "admin" });

        var controller = new AppOrgController(manager.Object, provisioner.Object);

        var result = await controller.CreateAsync(new CreateOrgAppHttpRequest
        {
            Code = "prov",
            Name = "Provisioned",
            InitialAdmin = new CatalogAdminAccountInput { Username = "admin", Password = "P@ss1" },
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
        provisioner.Verify(p => p.ProvisionOrgAdminAsync(
            TenantA, OrgX, It.IsAny<CatalogAdminAccountInput>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "BR-004: thiếu initialAdmin → 400 (OrgRequestGuard chặn trước CreateAsync)")]
    public async Task Create_missing_admin_throws_bad_request()
    {
        var manager = new Mock<IOrgManager>();
        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            controller.CreateAsync(new CreateOrgAppHttpRequest
            {
                Code = "x",
                Name = "X",
                InitialAdmin = null,
            }, CancellationToken.None));

        manager.Verify(m => m.CreateAsync(It.IsAny<CreateOrgInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "AC-028: Org cha ngoài tenant → OrgManager ném lỗi (EnsureParentAsync)")]
    public async Task Create_parent_outside_tenant_is_rejected_by_manager()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.CreateAsync(It.IsAny<CreateOrgInput>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(OrgErrorCode.NotFound));

        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            controller.CreateAsync(new CreateOrgAppHttpRequest
            {
                Code = "child",
                Name = "Child",
                ParentId = Guid.NewGuid(), // cha không tồn tại trong ambient tenant
                InitialAdmin = new CatalogAdminAccountInput { Username = "a", Password = "P@ss1" },
            }, CancellationToken.None));
    }

    [Fact(DisplayName = "BR-005: tenant đang khoá ghi → OrgManager ném ConflictException")]
    public async Task Create_under_write_locked_tenant_is_rejected()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.CreateAsync(It.IsAny<CreateOrgInput>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException(OrgErrorCode.Inactive));

        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<ConflictException>(() =>
            controller.CreateAsync(new CreateOrgAppHttpRequest
            {
                Code = "locked",
                Name = "Locked Tenant",
                InitialAdmin = new CatalogAdminAccountInput { Username = "a", Password = "P@ss1" },
            }, CancellationToken.None));
    }

    #endregion

    #region UpdateAsync

    [Fact(DisplayName = "AC-029: sửa tên Org trong ambient tenant → 200, trả descriptor mới")]
    public async Task Update_in_ambient_tenant_returns_ok()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.UpdateAsync(OrgX, It.IsAny<UpdateOrgInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeOrg(name: "Renamed"));

        var controller = new AppOrgController(manager.Object);

        var result = await controller.UpdateAsync(OrgX, new UpdateOrgHttpRequest
        {
            Code = "org1",
            Name = "Renamed",
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);
    }

    [Fact(DisplayName = "Đổi Code Org → BadRequestException 98309 (mã Org không đổi sau khi tạo)")]
    public async Task Update_different_code_throws_bad_request()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.UpdateAsync(OrgX, It.IsAny<UpdateOrgInput>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BadRequestException(OrgErrorCode.CodeImmutable));

        var controller = new AppOrgController(manager.Object);

        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            controller.UpdateAsync(OrgX, new UpdateOrgHttpRequest
            {
                Code = "new-code",
                Name = "Org 1",
            }, CancellationToken.None));

        Assert.Equal(OrgErrorCode.CodeImmutable, error.Code);
    }

    [Fact(DisplayName = "AC-030: sửa Org ngoài ambient tenant → NotFoundException (implicit scope)")]
    public async Task Update_outside_scope_throws_not_found()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdateOrgInput>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(OrgErrorCode.NotFound));

        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            controller.UpdateAsync(Guid.NewGuid(), new UpdateOrgHttpRequest
            {
                Code = "x",
                Name = "X",
            }, CancellationToken.None));
    }

    #endregion

    #region SetLockAsync

    [Fact(DisplayName = "AC-031: khoá ghi Org trong ambient tenant → 200")]
    public async Task SetLock_write_returns_ok()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.SetLockAsync(OrgX, CatalogLockLevel.Write, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeOrg(lockLevel: CatalogLockLevel.Write, effectiveLockLevel: CatalogLockLevel.Write));

        var controller = new AppOrgController(manager.Object);

        var result = await controller.SetLockAsync(OrgX, new SetCatalogLockHttpRequest
        {
            Level = CatalogLockLevel.Write,
        }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact(DisplayName = "AC-032: mở khoá (level=none) → 200")]
    public async Task SetLock_none_returns_ok()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.SetLockAsync(OrgX, CatalogLockLevel.None, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeOrg(lockLevel: CatalogLockLevel.None));

        var controller = new AppOrgController(manager.Object);

        var result = await controller.SetLockAsync(OrgX, new SetCatalogLockHttpRequest
        {
            Level = CatalogLockLevel.None,
        }, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact(DisplayName = "AC-033: khoá Org ngoài ambient tenant → NotFoundException")]
    public async Task SetLock_outside_scope_throws_not_found()
    {
        var manager = new Mock<IOrgManager>();
        manager.Setup(m => m.SetLockAsync(It.IsAny<Guid>(), It.IsAny<CatalogLockLevel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(OrgErrorCode.NotFound));

        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            controller.SetLockAsync(Guid.NewGuid(), new SetCatalogLockHttpRequest
            {
                Level = CatalogLockLevel.Write,
            }, CancellationToken.None));
    }

    [Fact(DisplayName = "thiếu hoặc sai level → BadRequestException (OrgRequestGuard)")]
    public async Task SetLock_missing_level_throws_bad_request()
    {
        var manager = new Mock<IOrgManager>();
        var controller = new AppOrgController(manager.Object);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            controller.SetLockAsync(OrgX, new SetCatalogLockHttpRequest
            {
                Level = null,
            }, CancellationToken.None));

        manager.Verify(m => m.SetLockAsync(It.IsAny<Guid>(), It.IsAny<CatalogLockLevel>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    #endregion
}
