namespace MesaPartesEsSalud.Tests;

/// <summary>
/// Datos ficticios compartidos por las pruebas (RD-03: nunca se usan datos personales reales).
/// </summary>
internal static class DatosDePrueba
{
    public static readonly DateTime Hoy = new(2026, 11, 16);

    public static Asegurado CrearAsegurado(string dni = "45871234", string nombre = "Maria Quispe")
    {
        return new Asegurado(dni, nombre);
    }

    public static Expediente CrearSubsidio(string codigo = "ESS-001", int dias = 30)
    {
        return new ExpedienteSubsidio(codigo, CrearAsegurado(), Hoy, dias);
    }

    public static Expediente CrearReclamo(string codigo = "ESS-002")
    {
        return new ExpedienteReclamo(codigo, CrearAsegurado("71234567", "Juan Perez"), Hoy, "Demora en entrega de medicamentos");
    }

    public static Expediente CrearHistoriaClinica(string codigo = "ESS-003")
    {
        return new ExpedienteHistoriaClinica(codigo, CrearAsegurado("30112233", "Rosa Flores"), Hoy, "HC-0457");
    }
}
