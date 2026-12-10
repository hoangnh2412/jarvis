using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Numbering;
using Platform.Numbering.Abstractions;
using Platform.Numbering.Enums;
using Platform.Numbering.Hooks;
using Platform.Numbering.Persistence;
using Platform.Numbering.Services;

namespace UnitTest.Numbering;

public class NumberingEngineTests
{
    private static readonly Guid TemplateId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid TenantId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    private static readonly Guid OrgId = Guid.Parse("cccccccc-0000-0000-0000-000000000001");

    private static NumberingTemplateEntity MakeTemplate(
        string key = "INVOICE",
        string format = "HD-{YYYY}-{SEQ:5}",
        ResetCycle resetCycle = ResetCycle.Yearly,
        int step = 1,
        bool historyEnabled = false,
        bool isActive = true) => new()
    {
        Id = TemplateId,
        TenantId = TenantId,
        OrgId = OrgId,
        Key = key,
        Format = format,
        ResetCycle = resetCycle,
        Step = step,
        HistoryEnabled = historyEnabled,
        IsActive = isActive,
        Description = "Test",
        CreatedAt = DateTime.UtcNow
    };

    private static NumberingSequenceEntity MakeSequence(
        long counter = 42,
        string state = "{}",
        string periodKey = "",
        string partitionKey = "") => new()
    {
        Id = Guid.NewGuid(),
        TemplateId = TemplateId,
        TenantId = TenantId,
        OrgId = OrgId,
        PeriodKey = periodKey,
        PartitionKey = partitionKey,
        Counter = counter,
        State = state,
        LastGeneratedAt = DateTime.UtcNow
    };

    private static NumberingHistoryEntity MakeHistory(
        long id = 1,
        long counter = 42,
        bool isDeleted = false) => new()
    {
        Id = id,
        TemplateId = TemplateId,
        TenantId = TenantId,
        OrgId = OrgId,
        PeriodKey = "2026",
        PartitionKey = "",
        Counter = counter,
        FormattedValue = $"HD-2026-{counter:D5}",
        GeneratedAt = DateTime.UtcNow,
        ContextJson = """{"invoiceId":"inv-001"}""",
        IsDeleted = isDeleted,
        DeletedAt = isDeleted ? DateTime.UtcNow : null
    };

    private static (NumberingEngine Engine, Mock<INumberingStore> Store) CreateEngine(
        INumberingPolicy? policy = null,
        string? policyKey = null)
    {
        var storeMock = new Mock<INumberingStore>();
        var services = new ServiceCollection();

        if (policy is not null && policyKey is not null)
            services.AddKeyedSingleton<INumberingPolicy>(policyKey, policy);

        var sp = services.BuildServiceProvider();
        var engine = new NumberingEngine(
            storeMock.Object,
            sp,
            NullLogger<NumberingEngine>.Instance);

        return (engine, storeMock);
    }

    // ─── NextAsync ───────────────────────────────────────────

    [Fact]
    public async Task Next_FirstCall_ReturnsStep()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        var result = await engine.NextAsync("INVOICE");

        Assert.Equal(1, result.Counter);
        Assert.Contains("00001", result.FormattedValue);
    }

    [Fact]
    public async Task Next_SecondCall_IncrementsByStep()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(step: 10));
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 10,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(20L);

        var result = await engine.NextAsync("INVOICE");
        Assert.Equal(20, result.Counter);
    }

    [Fact]
    public async Task Next_UnknownTemplate_ThrowsNotFound()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NumberingTemplateEntity?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => engine.NextAsync("UNKNOWN"));
    }

    [Fact]
    public async Task Next_InactiveTemplate_ThrowsBusiness()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(isActive: false));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => engine.NextAsync("INVOICE"));
        Assert.Equal(NumberingErrorCode.TemplateInactive.Code, ex.Code);
    }

    [Fact]
    public async Task Next_MissingPlaceholder_ThrowsBusiness()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(format: "{BRANCH}-{SEQ:5}"));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => engine.NextAsync("INVOICE"));
        Assert.Equal(NumberingErrorCode.PlaceholderMissing.Code, ex.Code);
        Assert.Contains("BRANCH", ex.SystemMessage!);
    }

    [Fact]
    public async Task Next_WithPartition_PassedToStore()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), "HN", 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        var result = await engine.NextAsync("INVOICE", partition: "HN");

        Assert.Equal("HN", result.Partition);
        store.Verify(s => s.IncrementAndGetAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<string>(), "HN", 1,
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── History ─────────────────────────────────────────────

    [Fact]
    public async Task Next_HistoryEnabled_AddsHistory()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(historyEnabled: true));
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        await engine.NextAsync("INVOICE");

        store.Verify(s => s.AddHistoryAsync(
            It.Is<NumberingHistoryEntity>(h => h.Counter == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Next_HistoryDisabled_NoHistory()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(historyEnabled: false));
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        await engine.NextAsync("INVOICE");

        store.Verify(s => s.AddHistoryAsync(
            It.IsAny<NumberingHistoryEntity>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Next_HistoryEnabled_StoresContext()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate(historyEnabled: true));
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        var ctx = new Dictionary<string, string> { ["invoiceId"] = "X", ["userId"] = "U" };
        await engine.NextAsync("INVOICE", context: ctx);

        store.Verify(s => s.AddHistoryAsync(
            It.Is<NumberingHistoryEntity>(h =>
                h.ContextJson.Contains("invoiceId") &&
                h.ContextJson.Contains("X")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── Guard ───────────────────────────────────────────────

    [Fact]
    public async Task Next_GuardPass_IncrementAndUpdateState()
    {
        var policy = new TestPolicy(b => b
            .Guard("lastDate", CompareOp.LessThan, "date")
            .WriteState("lastDate", "date"));

        var (engine, store) = CreateEngine(policy, "INVOICE");
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(state: """{"lastDate":"2026-12-03"}"""));
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.Is<string?>(st => st != null && st.Contains("2026-12-05")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(43L);

        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-05" };
        var result = await engine.NextAsync("INVOICE", context: ctx);

        Assert.Equal(43, result.Counter);
        store.Verify(s => s.IncrementAndGetAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<string>(), It.IsAny<string>(), 1,
            It.Is<string?>(st => st != null && st.Contains("2026-12-05")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Next_GuardFail_ThrowsBusiness_CounterUnchanged()
    {
        var policy = new TestPolicy(b => b
            .Guard("lastDate", CompareOp.LessThan, "date"));

        var (engine, store) = CreateEngine(policy, "INVOICE");
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(state: """{"lastDate":"2026-12-05"}"""));

        var ctx = new Dictionary<string, string> { ["date"] = "2026-12-03" };
        var ex = await Assert.ThrowsAsync<BusinessException>(() => engine.NextAsync("INVOICE", context: ctx));

        Assert.Equal(NumberingErrorCode.GuardFailed.Code, ex.Code);
        store.Verify(s => s.IncrementAndGetAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Next_NoPolicy_IncrementNormally()
    {
        var (engine, store) = CreateEngine(); // no policy registered
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.IncrementAndGetAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(),
                It.IsAny<string>(), It.IsAny<string>(), 1,
                It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);

        var result = await engine.NextAsync("INVOICE");
        Assert.Equal(1, result.Counter);

        // No guard check → no GetSequenceAsync call for guard purposes
        // (may still call for state if write states, but here no policy at all)
    }

    // ─── SetCounterAsync ─────────────────────────────────────

    [Fact]
    public async Task SetCounter_ValueGreaterOrEqual_Succeeds()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(counter: 42));

        await engine.SetCounterAsync("INVOICE", 500);

        store.Verify(s => s.SetCounterAsync(It.IsAny<Guid>(), 500, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetCounter_ValueLess_NoForce_ThrowsBusiness()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(counter: 42));

        var ex = await Assert.ThrowsAsync<BusinessException>(
            () => engine.SetCounterAsync("INVOICE", 10, force: false));

        Assert.Equal(NumberingErrorCode.CounterTooLow.Code, ex.Code);
        store.Verify(s => s.SetCounterAsync(It.IsAny<Guid>(), It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetCounter_ValueLess_WithForce_Succeeds()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(counter: 42));

        await engine.SetCounterAsync("INVOICE", 10, force: true);

        store.Verify(s => s.SetCounterAsync(It.IsAny<Guid>(), 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetCounter_SequenceNotFound_ThrowsNotFound()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NumberingSequenceEntity?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => engine.SetCounterAsync("INVOICE", 100));
    }

    // ─── FindByContextAsync ──────────────────────────────────

    [Fact]
    public async Task FindByContext_Found_ReturnsMapped()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.FindByContextAsync(TemplateId, "invoiceId", "X", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NumberingHistoryEntity> { MakeHistory() });

        var result = await engine.FindByContextAsync("INVOICE", "invoiceId", "X");

        Assert.NotNull(result);
        Assert.Equal(42, result.Counter);
    }

    [Fact]
    public async Task FindByContext_NotFound_ReturnsNull()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.FindByContextAsync(TemplateId, "invoiceId", "MISSING", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NumberingHistoryEntity>());

        var result = await engine.FindByContextAsync("INVOICE", "invoiceId", "MISSING");
        Assert.Null(result);
    }

    // ─── SoftDeleteHistoryAsync ──────────────────────────────

    [Fact]
    public async Task SoftDelete_MarksDeletedAndSaves()
    {
        var (engine, store) = CreateEngine();
        var entity = MakeHistory(id: 99, isDeleted: false);
        store.Setup(s => s.GetHistoryByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entity);

        await engine.SoftDeleteHistoryAsync(99);

        Assert.True(entity.IsDeleted);
        Assert.NotNull(entity.DeletedAt);
        store.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SoftDelete_AlreadyDeleted_ThrowsBusiness()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetHistoryByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeHistory(id: 99, isDeleted: true));

        var ex = await Assert.ThrowsAsync<BusinessException>(
            () => engine.SoftDeleteHistoryAsync(99));
        Assert.Equal(NumberingErrorCode.HistoryAlreadyDeleted.Code, ex.Code);
    }

    [Fact]
    public async Task SoftDelete_NotFound_ThrowsNotFound()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetHistoryByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((NumberingHistoryEntity?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => engine.SoftDeleteHistoryAsync(99));
    }

    // ─── GetCurrentAsync ─────────────────────────────────────

    [Fact]
    public async Task GetCurrent_Found_ReturnsCounter()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(TemplateId, It.IsAny<string>(), "", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeSequence(counter: 42));

        var result = await engine.GetCurrentAsync("INVOICE");
        Assert.Equal(42, result);
    }

    [Fact]
    public async Task GetCurrent_NoSequence_ReturnsNull()
    {
        var (engine, store) = CreateEngine();
        store.Setup(s => s.GetTemplateByKeyAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), "INVOICE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MakeTemplate());
        store.Setup(s => s.GetSequenceAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NumberingSequenceEntity?)null);

        var result = await engine.GetCurrentAsync("INVOICE");
        Assert.Null(result);
    }

    // ─── Test policy helper ──────────────────────────────────

    private sealed class TestPolicy(Action<NumberingRuleBuilder> configure) : INumberingPolicy
    {
        public void Configure(NumberingRuleBuilder rules) => configure(rules);
    }
}
