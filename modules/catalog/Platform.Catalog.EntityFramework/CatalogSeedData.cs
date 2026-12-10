namespace Platform.Catalog.EntityFramework;

/// <summary>
/// Seed data for System-scope catalog groups and items (CAT-BR-032, CAT-BR-033).
/// Fixed GUIDs ensure reproducibility across environments.
/// </summary>
public static class CatalogSeedData
{
    // ── Group IDs ────────────────────────────────────────────────────────
    public static readonly Guid JobTitleGroupId     = new("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid JobPositionGroupId  = new("a0000000-0000-0000-0000-000000000002");
    public static readonly Guid JobGradeGroupId     = new("a0000000-0000-0000-0000-000000000003");
    public static readonly Guid JobStepGroupId      = new("a0000000-0000-0000-0000-000000000004");
    public static readonly Guid UnitTypeGroupId     = new("a0000000-0000-0000-0000-000000000005");

    // ── Item IDs — JOB_TITLE ─────────────────────────────────────────────
    public static readonly Guid JtKsId  = new("b0000000-0000-0000-0001-000000000001");
    public static readonly Guid JtKtvId = new("b0000000-0000-0000-0001-000000000002");
    public static readonly Guid JtCnId  = new("b0000000-0000-0000-0001-000000000003");

    // ── Item IDs — JOB_POSITION ──────────────────────────────────────────
    public static readonly Guid JpTgdId = new("b0000000-0000-0000-0002-000000000001");
    public static readonly Guid JpGdId  = new("b0000000-0000-0000-0002-000000000002");
    public static readonly Guid JpPgdId = new("b0000000-0000-0000-0002-000000000003");
    public static readonly Guid JpTpId  = new("b0000000-0000-0000-0002-000000000004");
    public static readonly Guid JpPpId  = new("b0000000-0000-0000-0002-000000000005");
    public static readonly Guid JpNvId  = new("b0000000-0000-0000-0002-000000000006");

    // ── Item IDs — JOB_GRADE ─────────────────────────────────────────────
    public static readonly Guid JgG1Id = new("b0000000-0000-0000-0003-000000000001");
    public static readonly Guid JgG2Id = new("b0000000-0000-0000-0003-000000000002");
    public static readonly Guid JgG3Id = new("b0000000-0000-0000-0003-000000000003");

    // ── Item IDs — JOB_STEP (inter-group parent = JOB_GRADE items) ──────
    public static readonly Guid JsG1B1Id = new("b0000000-0000-0000-0004-000000000001");
    public static readonly Guid JsG1B2Id = new("b0000000-0000-0000-0004-000000000002");
    public static readonly Guid JsG2B1Id = new("b0000000-0000-0000-0004-000000000003");
    public static readonly Guid JsG3B1Id = new("b0000000-0000-0000-0004-000000000004");

    // ── Item IDs — UNIT_TYPE ─────────────────────────────────────────────
    public static readonly Guid UtPhongId = new("b0000000-0000-0000-0005-000000000001");
    public static readonly Guid UtBanId   = new("b0000000-0000-0000-0005-000000000002");
    public static readonly Guid UtNhomId  = new("b0000000-0000-0000-0005-000000000003");
    public static readonly Guid UtBpId    = new("b0000000-0000-0000-0005-000000000004");

    /// <summary>5 System groups (CAT-BR-033).</summary>
    public static CatalogGroupEntity[] GetGroups()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return
        [
            new CatalogGroupEntity
            {
                Id = JobTitleGroupId,
                Code = "JOB_TITLE",
                Name = "Chức danh",
                SortOrder = 1,
                IsSystem = true,
                CreatedAt = now,
            },
            new CatalogGroupEntity
            {
                Id = JobPositionGroupId,
                Code = "JOB_POSITION",
                Name = "Chức vụ",
                SortOrder = 2,
                IsSystem = true,
                CreatedAt = now,
            },
            new CatalogGroupEntity
            {
                Id = JobGradeGroupId,
                Code = "JOB_GRADE",
                Name = "Ngạch",
                SortOrder = 3,
                IsSystem = true,
                CreatedAt = now,
            },
            new CatalogGroupEntity
            {
                Id = JobStepGroupId,
                Code = "JOB_STEP",
                Name = "Bậc",
                ParentGroupCode = "JOB_GRADE",
                SortOrder = 4,
                IsSystem = true,
                CreatedAt = now,
            },
            new CatalogGroupEntity
            {
                Id = UnitTypeGroupId,
                Code = "UNIT_TYPE",
                Name = "Loại đơn vị",
                SortOrder = 5,
                IsSystem = true,
                CreatedAt = now,
            },
        ];
    }

    /// <summary>Seed items for all 5 System groups.</summary>
    public static CatalogItemEntity[] GetItems()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return
        [
            // ── JOB_TITLE: 3 items ──────────────────────────────────────
            NewItem(JtKsId,  "JOB_TITLE", "KS",  "Kỹ sư",        sortOrder: 1, now: now),
            NewItem(JtKtvId, "JOB_TITLE", "KTV", "Kế toán viên",  sortOrder: 2, now: now),
            NewItem(JtCnId,  "JOB_TITLE", "CN",  "Cử nhân",       sortOrder: 3, now: now),

            // ── JOB_POSITION: 6 items with intra-group hierarchy ────────
            // TGĐ → GĐ → PGĐ
            // TGĐ → TP → PP
            // NV (no parent)
            NewItem(JpTgdId, "JOB_POSITION", "TGD", "Tổng giám đốc",    sortOrder: 1, now: now),
            NewItem(JpGdId,  "JOB_POSITION", "GD",  "Giám đốc",         sortOrder: 2, now: now, parentInGroupItemId: JpTgdId),
            NewItem(JpPgdId, "JOB_POSITION", "PGD", "Phó giám đốc",     sortOrder: 3, now: now, parentInGroupItemId: JpGdId),
            NewItem(JpTpId,  "JOB_POSITION", "TP",  "Trưởng phòng",     sortOrder: 4, now: now, parentInGroupItemId: JpTgdId),
            NewItem(JpPpId,  "JOB_POSITION", "PP",  "Phó phòng",        sortOrder: 5, now: now, parentInGroupItemId: JpTpId),
            NewItem(JpNvId,  "JOB_POSITION", "NV",  "Nhân viên",        sortOrder: 6, now: now),

            // ── JOB_GRADE: 3 items ──────────────────────────────────────
            NewItem(JgG1Id, "JOB_GRADE", "G1", "Ngạch 1", sortOrder: 1, now: now),
            NewItem(JgG2Id, "JOB_GRADE", "G2", "Ngạch 2", sortOrder: 2, now: now),
            NewItem(JgG3Id, "JOB_GRADE", "G3", "Ngạch 3", sortOrder: 3, now: now),

            // ── JOB_STEP: 4 items with inter-group parent (→ JOB_GRADE) ─
            NewItem(JsG1B1Id, "JOB_STEP", "G1B1", "Ngạch 1 — Bậc 1", sortOrder: 1, now: now, parentItemId: JgG1Id),
            NewItem(JsG1B2Id, "JOB_STEP", "G1B2", "Ngạch 1 — Bậc 2", sortOrder: 2, now: now, parentItemId: JgG1Id),
            NewItem(JsG2B1Id, "JOB_STEP", "G2B1", "Ngạch 2 — Bậc 1", sortOrder: 3, now: now, parentItemId: JgG2Id),
            NewItem(JsG3B1Id, "JOB_STEP", "G3B1", "Ngạch 3 — Bậc 1", sortOrder: 4, now: now, parentItemId: JgG3Id),

            // ── UNIT_TYPE: 4 items ──────────────────────────────────────
            NewItem(UtPhongId, "UNIT_TYPE", "PHONG", "Phòng",    sortOrder: 1, now: now),
            NewItem(UtBanId,   "UNIT_TYPE", "BAN",   "Ban",      sortOrder: 2, now: now),
            NewItem(UtNhomId,  "UNIT_TYPE", "NHOM",  "Nhóm",     sortOrder: 3, now: now),
            NewItem(UtBpId,    "UNIT_TYPE", "BP",    "Bộ phận",  sortOrder: 4, now: now),
        ];
    }

    private static CatalogItemEntity NewItem(
        Guid id,
        string groupCode,
        string code,
        string name,
        int sortOrder,
        DateTime now,
        Guid? parentItemId = null,
        Guid? parentInGroupItemId = null)
    {
        return new CatalogItemEntity
        {
            Id = id,
            GroupCode = groupCode,
            Code = code,
            Name = name,
            SortOrder = sortOrder,
            IsActive = true,
            IsSystem = true,
            ParentItemId = parentItemId,
            ParentInGroupItemId = parentInGroupItemId,
            CreatedAt = now,
        };
    }
}
