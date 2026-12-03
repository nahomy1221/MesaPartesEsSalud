namespace MesaPartesEsSalud.Tests;

/// <summary>Pruebas de los reportes con LINQ (RF-07) y del guardado en JSON (RF-08, CE-02).</summary>
public class ReportesYRepositorioTests
{
    [Fact]
    public void Pendientes_Y_Vencidos_FiltranCorrectamenteSinModificarLaLista()
    {
        Expediente subsidio = DatosDePrueba.CrearSubsidio();          // plazo 15
        Expediente reclamo = DatosDePrueba.CrearReclamo();            // plazo 10
        Expediente historia = DatosDePrueba.CrearHistoriaClinica();   // plazo 5
        reclamo.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        reclamo.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));
        List<Expediente> lista = new() { subsidio, reclamo, historia };

        List<Expediente> pendientes = ReporteExpedientes.Pendientes(lista);
        List<Expediente> vencidos = ReporteExpedientes.Vencidos(lista, DatosDePrueba.Hoy.AddDays(12));

        Assert.Equal(2, pendientes.Count);       // subsidio e historia clínica
        Assert.Single(vencidos);                 // solo la historia clínica (plazo 5)
        Assert.Equal("ESS-003", vencidos[0].Codigo);
        Assert.Equal(3, lista.Count);            // la lista original no cambió
    }

    [Fact]
    public void ConteoPorEstado_AgrupaLosExpedientesPorSuEstadoActual()
    {
        Expediente atendido = DatosDePrueba.CrearReclamo();
        atendido.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        atendido.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));
        List<Expediente> lista = new() { DatosDePrueba.CrearSubsidio(), atendido, DatosDePrueba.CrearHistoriaClinica() };

        Dictionary<Estado, int> conteo = ReporteExpedientes.ConteoPorEstado(lista);

        Assert.Equal(2, conteo[Estado.Recibido]);
        Assert.Equal(1, conteo[Estado.Atendido]);
        Assert.False(conteo.ContainsKey(Estado.Archivado));
    }

    [Fact]
    public void PromedioDiasAtencion_CalculaElPromedioSoloDeLosAtendidos()
    {
        Expediente atendidoEn2Dias = DatosDePrueba.CrearReclamo("ESS-001");
        atendidoEn2Dias.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        atendidoEn2Dias.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));

        Expediente atendidoEn4Dias = DatosDePrueba.CrearHistoriaClinica("ESS-002");
        atendidoEn4Dias.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        atendidoEn4Dias.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(4));

        Expediente pendiente = DatosDePrueba.CrearSubsidio("ESS-003");

        Assert.Null(pendiente.DiasDeAtencion());
        Assert.Equal(3.0, ReporteExpedientes.PromedioDiasAtencion(new[] { atendidoEn2Dias, atendidoEn4Dias, pendiente }));
        Assert.Equal(0.0, ReporteExpedientes.PromedioDiasAtencion(new[] { pendiente }));
    }

    [Fact]
    public void Guardar_NoEscribeElDniCompleto_YCargarRecuperaLosExpedientes()
    {
        Expediente primero = DatosDePrueba.CrearSubsidio("ESS-001");   // DNI 45871234
        Expediente segundo = DatosDePrueba.CrearReclamo("ESS-002");    // DNI 71234567
        primero.CambiarEstado(Estado.Derivado, "Prestaciones", DatosDePrueba.Hoy.AddDays(1));
        string ruta = Path.Combine(Path.GetTempPath(), $"mesa_partes_prueba_{Guid.NewGuid():N}.json");

        try
        {
            RepositorioJson.Guardar(new[] { primero, segundo }, ruta);

            string contenido = File.ReadAllText(ruta);
            Assert.DoesNotContain("45871234", contenido); // CE-02
            Assert.DoesNotContain("71234567", contenido);

            List<Expediente> recuperados = RepositorioJson.Cargar(ruta);
            Assert.Equal(2, recuperados.Count);
            Assert.Equal("ESS-001", recuperados[0].Codigo);
            Assert.Equal(Estado.Derivado, recuperados[0].EstadoActual);
            Assert.Equal(2, recuperados[0].Historial.Count);
            Assert.True(recuperados[0].Asegurado.CoincideConDni("45871234")); // la huella se conserva
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}
