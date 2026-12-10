namespace Platform.Numbering.Hooks;

/// <summary>
/// Hook declarative — module nghiệp vụ implement để thêm guard/state vào câu SQL atomic.
/// Đăng ký DI keyed theo template key.
/// </summary>
public interface INumberingPolicy
{
    void Configure(NumberingRuleBuilder rules);
}
