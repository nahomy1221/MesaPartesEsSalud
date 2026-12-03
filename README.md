# Mesa de Partes digital · CAP III Independencia (EsSalud)

Prototipo académico (datos ficticios) del curso UAIN1288P Lenguajes de Programación · Grupo 06.
Diseño multiparadigma en C# (.NET): programación orientada a objetos, funcional (LINQ) y orientada a eventos.

## Estructura

| Carpeta / archivo | Contenido |
|---|---|
| `Program.cs` | Dominio (Asegurado, Expediente y subclases, GestorMesaPartes, ExpedienteFactory, ReporteExpedientes, RepositorioJson) y demostración por consola |
| `MesaPartesEsSalud.Web/` | **Aplicativo web**: API REST (ASP.NET Core Minimal API) + página `wwwroot/index.html`. Reutiliza las clases del dominio sin copiarlas |
| `MesaPartesEsSalud.Tests/` | 29 pruebas automatizadas (xUnit) del dominio |

## Cómo ejecutar el aplicativo web

Requisito: SDK de .NET 10.

```
dotnet run --project MesaPartesEsSalud.Web
```

Abrir en el navegador: http://localhost:5080

Desde la página: registrar expedientes, buscar por código, derivar/atender/archivar,
ver reportes, simular el paso de los días para disparar la alerta de plazos y guardar en JSON.
Con "Cargar datos de demostración" se cargan 3 expedientes ficticios.

## Cómo ejecutar la versión de consola y las pruebas

```
dotnet run
dotnet test MesaPartesEsSalud.Tests
```

## Protección de datos personales (Ley N.° 29733)

El DNI se valida y no se guarda en texto plano: solo se conservan su versión enmascarada (`****1234`)
y una huella HMAC-SHA256. La API nunca devuelve el DNI completo. La clave se lee de la variable de entorno
`MESAPARTES_CLAVE` (el valor de desarrollo por defecto es solo para el prototipo).
