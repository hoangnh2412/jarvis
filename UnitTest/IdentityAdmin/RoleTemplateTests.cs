using Platform.Modules.IdentityAdmin.Authorization;

namespace UnitTest.IdentityAdmin;

/// <summary>IAM-BR-037: danh sách mẫu vai trò tham chiếu — dữ liệu tĩnh.</summary>
public sealed class RoleTemplateTests
{
    [Fact]
    public void Templates_list_is_not_empty()
    {
        Assert.NotEmpty(RoleTemplateDefinitions.All);
    }

    [Fact]
    public void Each_template_has_required_fields()
    {
        foreach (var template in RoleTemplateDefinitions.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(template.Name), $"Template Name is empty");
            Assert.False(string.IsNullOrWhiteSpace(template.DisplayName), $"Template DisplayName is empty for {template.Name}");
            Assert.True(template.RoleLevel > 0, $"Template {template.Name} has invalid RoleLevel {template.RoleLevel}");
            Assert.NotNull(template.Permissions);
            Assert.NotNull(template.Policies);
        }
    }

    [Fact]
    public void Template_names_are_unique()
    {
        var names = RoleTemplateDefinitions.All.Select(t => t.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData("chairman", 700)]
    [InlineData("director", 600)]
    [InlineData("department-manager", 500)]
    [InlineData("employee", 100)]
    public void Known_templates_have_expected_role_level(string name, int expectedLevel)
    {
        var template = RoleTemplateDefinitions.All.FirstOrDefault(t => t.Name == name);
        Assert.NotNull(template);
        Assert.Equal(expectedLevel, template.RoleLevel);
    }

    [Fact]
    public void Employee_template_has_minimal_permissions()
    {
        var employee = RoleTemplateDefinitions.All.First(t => t.Name == "employee");
        Assert.Single(employee.Permissions);
        Assert.Contains("Org.View", employee.Permissions);
    }

    [Fact]
    public void Chairman_template_has_management_permissions()
    {
        var chairman = RoleTemplateDefinitions.All.First(t => t.Name == "chairman");
        Assert.Contains("System.User.Manage", chairman.Permissions);
        Assert.Contains("System.Role.Manage", chairman.Permissions);
        Assert.Contains("System.Company.Manage", chairman.Permissions);
    }

    [Fact]
    public void Role_levels_are_ordered_descending()
    {
        var levels = RoleTemplateDefinitions.All.Select(t => t.RoleLevel).ToList();
        for (var i = 0; i < levels.Count - 1; i++)
        {
            Assert.True(levels[i] >= levels[i + 1],
                $"Template at index {i} (level {levels[i]}) should be >= template at index {i + 1} (level {levels[i + 1]})");
        }
    }
}
