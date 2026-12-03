// Aplicación web de la Mesa de Partes digital (CAP III Independencia, EsSalud).
// Capa delgada (API REST + página HTML) sobre las clases reales del dominio: no duplica reglas de negocio.
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.AspNetCore.StaticFiles;
using MesaPartesEsSalud;

var builder = WebApplication.CreateBuilder(args);
if (Environment.GetEnvironmentVariable("ASPNETCORE_URLS") is null)
    builder.WebHost.UseUrls("http://localhost:5080");
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

WebApplication app = builder.Build();
FileExtensionContentTypeProvider tipos = new();
tipos.Mappings[".avif"] = "image/avif";
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = tipos });

GestorMesaPartes gestor = GestorMesaPartes.Instancia;   // Singleton: la misma instancia que la consola
object candado = new();                                  // el gestor no es seguro entre hilos (límite de la sección 1.6)
List<AlertaVista> alertas = new();
List<Channel<AlertaVista>> oyentes = new();
JsonSerializerOptions jsonOpc = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
string rutaJson = Path.Combine(Path.GetTempPath(), "expedientes_mesa_partes_web.json");

// Patrón Observer: la web se suscribe al evento; guarda la alerta y la empuja a los navegadores conectados (SSE).
void Notificar(object? origen, PlazoVencidoEventArgs e)
{
    AlertaVista a = new(e.Expediente.Codigo, e.Expediente.Tipo, e.DiasDeRetraso);
    alertas.Add(a);
    lock (oyentes) { foreach (Channel<AlertaVista> c in oyentes) c.Writer.TryWrite(a); }
}
gestor.AlertaPlazoVencido += Notificar;

// Traduce las excepciones del dominio a códigos HTTP: un dato inválido nunca tumba el servidor.
IResult Ejecutar(Func<IResult> accion)
{
    try { lock (candado) { return accion(); } }
    catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
    catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
    catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
}

app.MapPost("/api/expedientes", (RegistroSolicitud d) => Ejecutar(() =>
{
    Expediente nuevo = gestor.RegistrarExpediente(d.Tipo, d.Dni ?? "", d.Nombre ?? "", d.Detalle ?? "", DateTime.Today);
    return Results.Created($"/api/expedientes/{nuevo.Codigo}", Vista(nuevo, DateTime.Today));
}));

app.MapGet("/api/expedientes", (DateTime? hoy) => Ejecutar(() =>
    Results.Ok(gestor.ObtenerTodos().Select(e => Vista(e, (hoy ?? DateTime.Today).Date)).ToList())));

app.MapGet("/api/expedientes/{codigo}", (string codigo, DateTime? hoy) => Ejecutar(() =>
{
    Expediente? e = gestor.BuscarPorCodigo(codigo);
    return e is null ? Results.NotFound(new { error = $"No existe el expediente {codigo}." })
                     : Results.Ok(Vista(e, (hoy ?? DateTime.Today).Date));
}));

app.MapPost("/api/expedientes/{codigo}/derivar", (string codigo, AreaSolicitud d) => Ejecutar(() =>
{
    if (string.IsNullOrWhiteSpace(d.Area)) throw new ArgumentException("Indique el área de derivación.");
    gestor.Derivar(codigo, d.Area.Trim(), DateTime.Today);
    return Results.Ok(Vista(gestor.BuscarPorCodigo(codigo)!, DateTime.Today));
}));

app.MapPost("/api/expedientes/{codigo}/atender", (string codigo, ResponsableSolicitud d) => Ejecutar(() =>
{
    if (string.IsNullOrWhiteSpace(d.Responsable)) throw new ArgumentException("Indique el responsable.");
    gestor.Atender(codigo, d.Responsable.Trim(), DateTime.Today);
    return Results.Ok(Vista(gestor.BuscarPorCodigo(codigo)!, DateTime.Today));
}));

app.MapPost("/api/expedientes/{codigo}/archivar", (string codigo, ResponsableSolicitud d) => Ejecutar(() =>
{
    if (string.IsNullOrWhiteSpace(d.Responsable)) throw new ArgumentException("Indique el responsable.");
    gestor.Archivar(codigo, d.Responsable.Trim(), DateTime.Today);
    return Results.Ok(Vista(gestor.BuscarPorCodigo(codigo)!, DateTime.Today));
}));

// RF-07: reportes con las funciones de orden superior (LINQ) de ReporteExpedientes.
app.MapGet("/api/reportes", (DateTime? hoy) => Ejecutar(() =>
{
    DateTime fecha = (hoy ?? DateTime.Today).Date;
    IReadOnlyList<Expediente> todos = gestor.ObtenerTodos();
    return Results.Ok(new ReporteVista(todos.Count, ReporteExpedientes.Pendientes(todos).Count,
        ReporteExpedientes.Vencidos(todos, fecha).Count,
        ReporteExpedientes.ConteoPorEstado(todos).ToDictionary(p => p.Key.ToString(), p => p.Value),
        ReporteExpedientes.ConteoPorTipo(todos).ToDictionary(p => p.Key.ToString(), p => p.Value),
        ReporteExpedientes.PromedioDiasAtencion(todos), fecha));
}));

// RF-06: revisa plazos a una fecha (permite simular el paso de los días) y dispara el evento.
app.MapPost("/api/verificar-plazos", (DateTime? hoy) => Ejecutar(() =>
{
    DateTime fecha = (hoy ?? DateTime.Today).Date;
    alertas.Clear();
    gestor.VerificarVencimientos(fecha);
    return Results.Ok(new { fecha, alertas = alertas.ToList() });
}));

// Alertas en vivo (Server-Sent Events): cada navegador conectado recibe las alertas que publica el gestor.
app.MapGet("/api/alertas", async (HttpContext ctx) =>
{
    Channel<AlertaVista> canal = Channel.CreateUnbounded<AlertaVista>();
    lock (oyentes) oyentes.Add(canal);
    ctx.Response.ContentType = "text/event-stream";
    ctx.Response.Headers.CacheControl = "no-cache";
    try
    {
        await ctx.Response.WriteAsync(": conectado\n\n");
        await ctx.Response.Body.FlushAsync();
        await foreach (AlertaVista a in canal.Reader.ReadAllAsync(ctx.RequestAborted))
        {
            await ctx.Response.WriteAsync($"data: {JsonSerializer.Serialize(a, jsonOpc)}\n\n");
            await ctx.Response.Body.FlushAsync();
        }
    }
    catch (OperationCanceledException) { }
    finally { lock (oyentes) oyentes.Remove(canal); }
});

app.MapPost("/api/guardar", () => Ejecutar(() =>
{
    RepositorioJson.Guardar(gestor.ObtenerTodos(), rutaJson);
    return Results.Ok(new { archivo = rutaJson, cantidad = gestor.ObtenerTodos().Count });
}));

// Reiniciar() del dominio borra las suscripciones al evento, así que la web se vuelve a suscribir.
app.MapPost("/api/reiniciar", () => Ejecutar(() =>
{
    gestor.Reiniciar();
    gestor.AlertaPlazoVencido += Notificar;
    alertas.Clear();
    return Results.Ok();
}));

app.MapPost("/api/demo", () => Ejecutar(() =>
{
    if (gestor.ObtenerTodos().Count > 0)
        throw new InvalidOperationException("Ya hay expedientes; la demostración solo carga datos en un sistema vacío.");
    gestor.RegistrarExpediente(TipoTramite.Subsidio, "40000001", "Rosa Mendoza (ficticia)", "20", DateTime.Today);
    gestor.RegistrarExpediente(TipoTramite.Reclamo, "40000002", "Luis Paredes (ficticio)", "Demora en la atención", DateTime.Today);
    gestor.RegistrarExpediente(TipoTramite.HistoriaClinica, "40000003", "Carmen Rojas (ficticia)", "HC-4521", DateTime.Today);
    return Results.Ok(new { cantidad = gestor.ObtenerTodos().Count });
}));

app.Run();

// Del asegurado solo salen nombre y DNI enmascarado.
static ExpedienteVista Vista(Expediente e, DateTime hoy) => new(
    e.Codigo, e.Tipo, e.Detalle, e.Asegurado.NombreCompleto, e.Asegurado.DniEnmascarado, e.EstadoActual,
    e.FechaRegistro, e.FechaLimite(), e.PlazoDias, e.EstaVencido(hoy),
    e.Historial.Select(m => new MovimientoVista(m.Estado, m.Fecha, m.Responsable, m.Observacion)).ToList());

public record RegistroSolicitud(TipoTramite Tipo, string? Dni, string? Nombre, string? Detalle);
public record AreaSolicitud(string? Area);
public record ResponsableSolicitud(string? Responsable);
public record MovimientoVista(Estado Estado, DateTime Fecha, string Responsable, string Observacion);
public record ExpedienteVista(string Codigo, TipoTramite Tipo, string Detalle, string Asegurado, string DniEnmascarado,
    Estado Estado, DateTime FechaRegistro, DateTime FechaLimite, int PlazoDias, bool Vencido, List<MovimientoVista> Historial);
public record AlertaVista(string Codigo, TipoTramite Tipo, int DiasDeRetraso);
public record ReporteVista(int Total, int Pendientes, int Vencidos, Dictionary<string, int> PorEstado,
    Dictionary<string, int> PorTipo, double PromedioDiasAtencion, DateTime Fecha);
