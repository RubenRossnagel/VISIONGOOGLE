using GymPilates.Domain.Entities;
using GymPilates.Domain.Enums;
using GymPilates.Domain.Services;

namespace GymPilates.Domain.Tests;

public class EstadoCuotaCalculatorTests
{
    private readonly EstadoCuotaCalculator _calculator = new();

    [Fact]
    public void PagarDia01DelMes_DebeVencerDia01DelMesSiguiente()
    {
        var fechaPago = new DateOnly(2026, 3, 1);

        var vencimiento = _calculator.CalcularFechaVencimiento(fechaPago);

        Assert.Equal(new DateOnly(2026, 4, 1), vencimiento);
    }

    [Fact]
    public void PagarDia15DelMes_DebeVencerDia15DelMesSiguiente()
    {
        var fechaPago = new DateOnly(2026, 3, 15);

        var vencimiento = _calculator.CalcularFechaVencimiento(fechaPago);

        Assert.Equal(new DateOnly(2026, 4, 15), vencimiento);
    }

    [Fact]
    public void PagarAdelantado_ExtiendeUnMesDesdeVencimientoActual()
    {
        var vencimientoActual = new DateOnly(2026, 4, 1);
        var fechaPagoAdelantado = new DateOnly(2026, 3, 28);

        var nuevoVencimiento = _calculator.CalcularFechaVencimiento(fechaPagoAdelantado, vencimientoActual);

        Assert.Equal(new DateOnly(2026, 5, 1), nuevoVencimiento);
    }

    [Fact]
    public void AlumnoQuePagoEl01_EstaHabilitadoEl31_YDenegadoEl01DelMesSiguiente()
    {
        var alumno = new Alumno { Id = "a1", Dni = "35111222", Nombre = "Lucía", Apellido = "Pérez" };
        var grupo = new Grupo
        {
            Id = "g1",
            Nombre = "Grupo A",
            PrecioMensual = 35000,
            Dias = [DiaSemana.Lunes, DiaSemana.Martes, DiaSemana.Jueves],
            HoraInicio = "19:00",
            HoraFin = "21:00"
        };
        var inscripcion = new InscripcionGrupo { AlumnoId = "a1", GrupoId = "g1", Activa = true };
        var pago = new Pago
        {
            AlumnoId = "a1",
            GrupoId = "g1",
            Monto = 35000,
            FechaPago = new DateOnly(2026, 3, 1),
            FechaVencimiento = new DateOnly(2026, 4, 1)
        };

        var el31DeMarzo = _calculator.EvaluarAlumno(alumno, [inscripcion], [grupo], [pago], new DateOnly(2026, 3, 31));
        var el01DeAbril = _calculator.EvaluarAlumno(alumno, [inscripcion], [grupo], [pago], new DateOnly(2026, 4, 1));

        Assert.Equal(EstadoAlumno.Habilitado, el31DeMarzo.Estado);
        Assert.Equal(EstadoCuotaCalculator.MensajeHabilitado, el31DeMarzo.MensajePrincipal);

        Assert.Equal(EstadoAlumno.AccesoDenegado, el01DeAbril.Estado);
        Assert.Equal(EstadoCuotaCalculator.MensajeDenegado, el01DeAbril.MensajePrincipal);
    }

    [Fact]
    public void AlumnoConVariosGrupos_SiDebeUno_AccesoDenegadoIndicandoGrupo()
    {
        var alumno = new Alumno { Id = "a1", Dni = "30123456", Nombre = "Sofía", Apellido = "Gómez" };
        var grupoA = new Grupo { Id = "gA", Nombre = "Pilates Reformer A", PrecioMensual = 40000 };
        var grupoB = new Grupo { Id = "gB", Nombre = "Stretching B", PrecioMensual = 25000 };
        var inscripciones = new[]
        {
            new InscripcionGrupo { AlumnoId = "a1", GrupoId = "gA", Activa = true },
            new InscripcionGrupo { AlumnoId = "a1", GrupoId = "gB", Activa = true }
        };
        var pagos = new[]
        {
            new Pago
            {
                AlumnoId = "a1",
                GrupoId = "gA",
                Monto = 40000,
                FechaPago = new DateOnly(2026, 3, 1),
                FechaVencimiento = new DateOnly(2026, 4, 1)
            }
        };

        var resultado = _calculator.EvaluarAlumno(alumno, inscripciones, [grupoA, grupoB], pagos, new DateOnly(2026, 3, 10));

        Assert.Equal(EstadoAlumno.AccesoDenegado, resultado.Estado);
        Assert.Contains("Stretching B", resultado.Detalle);
    }

    [Fact]
    public void UsuarioAdminPorDefecto_EsProtegido()
    {
        var admin = new Usuario { NombreUsuario = "Admin", Rol = RolUsuario.Admin, EsSistemaProtegido = true };
        var adminSinFlag = new Usuario { NombreUsuario = "admin", Rol = RolUsuario.Admin, EsSistemaProtegido = false };
        var operador = new Usuario { NombreUsuario = "recepcion1", Rol = RolUsuario.Operador };

        Assert.True(admin.EsAdminProtegido);
        Assert.True(adminSinFlag.EsAdminProtegido);
        Assert.False(operador.EsAdminProtegido);
    }

    [Fact]
    public void NormalizarDni_EliminaPuntosEspaciosYGuiones()
    {
        Assert.Equal("41419180", Alumno.NormalizarDni("41.419.180"));
        Assert.Equal("35123456", Alumno.NormalizarDni(" 35-123-456 "));
    }
}
