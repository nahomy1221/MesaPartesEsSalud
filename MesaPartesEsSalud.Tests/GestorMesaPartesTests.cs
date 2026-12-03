namespace MesaPartesEsSalud.Tests;

/// <summary>
/// Pruebas del GestorMesaPartes (Singleton + Observer). Como el gestor es una instancia única
/// compartida, cada prueba lo reinicia al empezar y al terminar, y todas pertenecen a la misma
/// colección de xUnit para que no se ejecuten al mismo tiempo.
/// </summary>
[Collection("Gestor")]
public class GestorMesaPartesTests : IDisposable
{
    private readonly GestorMesaPartes gestor = GestorMesaPartes.Instancia;

    public GestorMesaPartesTests()
    {
        gestor.Reiniciar();
    }

    public void Dispose()
    {
        gestor.Reiniciar();
    }

    [Fact]
    public void Instancia_DevuelveSiempreElMismoGestor()
    {
        Assert.Same(GestorMesaPartes.Instancia, GestorMesaPartes.Instancia);
    }

    [Fact]
    public void RegistrarExpediente_AsignaCodigosCorrelativos()
    {
        Expediente primero = gestor.RegistrarExpediente(TipoTramite.Subsidio, "45871234", "Maria Quispe", "30", DatosDePrueba.Hoy);
        Expediente segundo = gestor.RegistrarExpediente(TipoTramite.Reclamo, "71234567", "Juan Perez", "Demora", DatosDePrueba.Hoy);

        Assert.Equal("ESS-001", primero.Codigo);
        Assert.Equal("ESS-002", segundo.Codigo);
    }

    [Fact]
    public void RegistroInvalido_NoAvanzaElCorrelativo()
    {
        Assert.Throws<ArgumentException>(
            () => gestor.RegistrarExpediente(TipoTramite.HistoriaClinica, "123", "Carlos Ruiz", "HC-992", DatosDePrueba.Hoy));

        Expediente valido = gestor.RegistrarExpediente(TipoTramite.HistoriaClinica, "30112233", "Rosa Flores", "HC-0457", DatosDePrueba.Hoy);

        Assert.Equal("ESS-001", valido.Codigo); // el error no consumió el código
        Assert.Single(gestor.ObtenerTodos());
    }

    [Fact]
    public void BuscarPorCodigo_NoDistingueMayusculasYDevuelveNullSiNoExiste()
    {
        gestor.RegistrarExpediente(TipoTramite.Subsidio, "45871234", "Maria Quispe", "30", DatosDePrueba.Hoy);

        Assert.NotNull(gestor.BuscarPorCodigo("ess-001"));
        Assert.Null(gestor.BuscarPorCodigo("ESS-999"));
    }

    [Fact]
    public void Atender_UnExpedienteQueNoExiste_LanzaKeyNotFoundException()
    {
        Assert.Throws<KeyNotFoundException>(() => gestor.Atender("ESS-999", "Mesa de Partes", DatosDePrueba.Hoy));
    }

    [Fact]
    public void AlertaPlazoVencido_SePublicaSoloParaPendientesFueraDePlazo()
    {
        gestor.RegistrarExpediente(TipoTramite.Subsidio, "45871234", "Maria Quispe", "30", DatosDePrueba.Hoy);                 // ESS-001, plazo 15: en plazo
        gestor.RegistrarExpediente(TipoTramite.Reclamo, "71234567", "Juan Perez", "Demora", DatosDePrueba.Hoy);                // ESS-002, plazo 10: se atiende
        gestor.RegistrarExpediente(TipoTramite.HistoriaClinica, "30112233", "Rosa Flores", "HC-0457", DatosDePrueba.Hoy);      // ESS-003, plazo 5: vencido
        gestor.Derivar("ESS-002", "Legal", DatosDePrueba.Hoy.AddDays(1));
        gestor.Atender("ESS-002", "Legal", DatosDePrueba.Hoy.AddDays(2));

        List<PlazoVencidoEventArgs> alertas = new();
        gestor.AlertaPlazoVencido += (_, e) => alertas.Add(e);

        List<Expediente> vencidos = gestor.VerificarVencimientos(DatosDePrueba.Hoy.AddDays(12));

        Assert.Single(vencidos);
        Assert.Single(alertas);                              // CE-04: solo para el pendiente fuera de plazo
        Assert.Equal("ESS-003", alertas[0].Expediente.Codigo);
        Assert.Equal(7, alertas[0].DiasDeRetraso);           // 12 días menos el plazo de 5
    }
}
