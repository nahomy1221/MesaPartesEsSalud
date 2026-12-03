using System.Reflection;

namespace MesaPartesEsSalud.Tests;

/// <summary>Pruebas de la clase Asegurado: validación y protección del DNI (RF-02, RF-08, RD-02).</summary>
public class AseguradoTests
{
    [Fact]
    public void ValidarDni_AceptaUnDniDeOchoDigitos()
    {
        Assert.True(Asegurado.ValidarDni("45871234"));
    }

    [Theory]
    [InlineData("123")]        // muy corto
    [InlineData("123456789")]  // muy largo
    [InlineData("4587123A")]   // con letra
    [InlineData("")]           // vacío
    public void ValidarDni_RechazaFormatosInvalidos(string dni)
    {
        Assert.False(Asegurado.ValidarDni(dni));
    }

    [Fact]
    public void Constructor_EnmascaraElDni()
    {
        Asegurado asegurado = DatosDePrueba.CrearAsegurado("45871234");

        Assert.Equal("****1234", asegurado.DniEnmascarado);
    }

    [Fact]
    public void Constructor_NoConservaElDniEnTextoPlano()
    {
        const string dni = "45871234";
        Asegurado asegurado = DatosDePrueba.CrearAsegurado(dni);

        // Ningún campo de texto del objeto puede ser igual al DNI completo.
        IEnumerable<FieldInfo> camposDeTexto = typeof(Asegurado)
            .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(campo => campo.FieldType == typeof(string));

        foreach (FieldInfo campo in camposDeTexto)
        {
            Assert.NotEqual(dni, (string?)campo.GetValue(asegurado));
        }

        Assert.DoesNotContain(dni, asegurado.DniEnmascarado);
    }

    [Fact]
    public void Constructor_ConDniInvalido_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Asegurado("123", "Carlos Ruiz"));
    }

    [Fact]
    public void Constructor_ConNombreVacio_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Asegurado("45871234", "   "));
    }

    [Fact]
    public void CoincideConDni_VerificaPorHuellaSinGuardarElDni()
    {
        Asegurado asegurado = DatosDePrueba.CrearAsegurado("45871234");

        Assert.True(asegurado.CoincideConDni("45871234"));
        Assert.False(asegurado.CoincideConDni("99999999"));
    }
}
