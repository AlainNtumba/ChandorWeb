namespace ChandorAdmin.Services.Auth;

public static class DepartmentPermissionCodes
{
    public static string Access(Guid departmentId) => departmentId.ToString();

    public static string MemberAdmin(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.Admin");

    public static string MemberSystem(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.System");

    public static string SystemAdmin() => "System";

    public static string MemberView(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.Voir");

    public static string MemberCreate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.Créer");

    public static string MemberUpdate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.Modifier");

    public static string MemberDelete(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Member.Supprimer");

    public static string FinanceView(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Finance.Voir");

    public static string FinanceCreate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Finance.Créer");

    public static string FinanceUpdate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Finance.Modifier");

    public static string FinanceDelete(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Finance.Supprimer");

    public static string SecretariatView(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Secrétariat.Voir");

    public static string SecretariatCreate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Secrétariat.Créer");

    public static string SecretariatUpdate(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Secrétariat.Modifier");

    public static string SecretariatDelete(Guid departmentId) =>
        string.Concat(departmentId.ToString(), ".Secrétariat.Supprimer");
}
