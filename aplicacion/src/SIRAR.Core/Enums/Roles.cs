namespace SIRAR.Core.Enums;

public static class Roles
{
    public const string Student = "ESTUDIANTE";
    public const string Coordinator = "COORDINADOR";
    public const string Administrator = "ADMINISTRADOR";

    public const string Staff = Coordinator + "," + Administrator;
    public const string All = Student + "," + Coordinator + "," + Administrator;
}
