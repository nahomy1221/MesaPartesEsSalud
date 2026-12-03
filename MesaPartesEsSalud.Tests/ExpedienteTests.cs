namespace MesaPartesEsSalud.Tests;

/// <summary>Pruebas de Expediente, sus subclases y la fábrica (RF-01, RF-03, RF-04, RF-06).</summary>
public class ExpedienteTests
{
    [Fact]
    public void PlazoDias_EsPolimorficoSegunElTipoDeExpediente()
    {
        // Se usan como Expediente, sin preguntar el tipo concreto.
        List<Expediente> expedientes = new()
        {
            DatosDePrueba.CrearSubsidio(),
            DatosDePrueba.CrearReclamo(),
            DatosDePrueba.CrearHistoriaClinica()
        };

        Assert.Equal(new[] { 15, 10, 5 }, expedientes.Select(e => e.PlazoDias).ToArray());
    }

    [Fact]
    public void CambiarEstado_RechazaSaltosYConservaElEstado()
    {
        Expediente expediente = DatosDePrueba.CrearReclamo();

        // Saltar de Recibido a Atendido no está permitido (CE-01).
        Assert.Throws<InvalidOperationException>(
            () => expediente.CambiarEstado(Estado.Atendido, "Mesa de Partes", DatosDePrueba.Hoy));

        Assert.Equal(Estado.Recibido, expediente.EstadoActual);
        Assert.Single(expediente.Historial);
    }

    [Fact]
    public void CambiarEstado_AvanzaEnOrdenYRegistraElHistorial()
    {
        Expediente expediente = DatosDePrueba.CrearReclamo();

        expediente.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        expediente.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));
        expediente.CambiarEstado(Estado.Archivado, "Archivo", DatosDePrueba.Hoy.AddDays(3));

        Assert.Equal(Estado.Archivado, expediente.EstadoActual);
        Assert.Equal(4, expediente.Historial.Count); // el registro inicial + 3 movimientos
        Assert.Equal("Legal", expediente.Historial[1].Responsable);
    }

    [Fact]
    public void CambiarEstado_EnUnExpedienteArchivado_LanzaInvalidOperationException()
    {
        Expediente expediente = DatosDePrueba.CrearReclamo();
        expediente.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        expediente.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));
        expediente.CambiarEstado(Estado.Archivado, "Archivo", DatosDePrueba.Hoy.AddDays(3));

        Assert.Throws<InvalidOperationException>(
            () => expediente.CambiarEstado(Estado.Archivado, "Archivo", DatosDePrueba.Hoy.AddDays(4)));
    }

    [Fact]
    public void EstaVencido_SoloSiSigueSiendoPendienteYPasoSuPlazo()
    {
        Expediente reclamo = DatosDePrueba.CrearReclamo(); // plazo de 10 días

        Assert.False(reclamo.EstaVencido(DatosDePrueba.Hoy.AddDays(10))); // justo en el límite
        Assert.True(reclamo.EstaVencido(DatosDePrueba.Hoy.AddDays(11)));  // un día después

        // Una vez atendido ya no está pendiente, así que no cuenta como vencido.
        reclamo.CambiarEstado(Estado.Derivado, "Legal", DatosDePrueba.Hoy.AddDays(1));
        reclamo.CambiarEstado(Estado.Atendido, "Legal", DatosDePrueba.Hoy.AddDays(2));
        Assert.False(reclamo.EstaVencido(DatosDePrueba.Hoy.AddDays(30)));
    }

    [Fact]
    public void Subsidio_ConDiasDeIncapacidadNoPositivos_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => DatosDePrueba.CrearSubsidio(dias: 0));
    }

    [Theory]
    [InlineData(TipoTramite.Subsidio, "30", 15)]
    [InlineData(TipoTramite.Reclamo, "Demora en la atención", 10)]
    [InlineData(TipoTramite.HistoriaClinica, "HC-0457", 5)]
    public void Factory_CreaElExpedienteQueCorrespondeAlTipo(TipoTramite tipo, string detalle, int plazoEsperado)
    {
        Expediente expediente = ExpedienteFactory.Crear(
            tipo, "ESS-001", DatosDePrueba.CrearAsegurado(), DatosDePrueba.Hoy, detalle);

        Assert.Equal(tipo, expediente.Tipo);
        Assert.Equal(plazoEsperado, expediente.PlazoDias);
        Assert.Equal(detalle, expediente.Detalle);
    }
}
