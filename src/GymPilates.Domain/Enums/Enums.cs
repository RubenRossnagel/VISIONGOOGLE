namespace GymPilates.Domain.Enums;

public enum RolUsuario
{
    Admin = 1,
    Operador = 2
}

public enum EstadoAlumno
{
    Habilitado = 1,
    AccesoDenegado = 2
}

public enum EstadoAprobacionAlumno
{
    Aprobado = 1,
    Pendiente = 2,
    Rechazado = 3
}

public enum MetodoPago
{
    Efectivo = 1,
    Transferencia = 2,
    Debito = 3,
    Credito = 4,
    Otro = 5
}

public enum DiaSemana
{
    Lunes = 1,
    Martes = 2,
    Miercoles = 3,
    Jueves = 4,
    Viernes = 5,
    Sabado = 6,
    Domingo = 7
}

public static class EnumDisplayExtensions
{
    public static string ToNombreCorto(this DiaSemana dia) => dia switch
    {
        DiaSemana.Lunes => "Lun",
        DiaSemana.Martes => "Mar",
        DiaSemana.Miercoles => "Mié",
        DiaSemana.Jueves => "Jue",
        DiaSemana.Viernes => "Vie",
        DiaSemana.Sabado => "Sáb",
        DiaSemana.Domingo => "Dom",
        _ => dia.ToString()
    };

    public static string ToNombreLargo(this DiaSemana dia) => dia switch
    {
        DiaSemana.Lunes => "Lunes",
        DiaSemana.Martes => "Martes",
        DiaSemana.Miercoles => "Miércoles",
        DiaSemana.Jueves => "Jueves",
        DiaSemana.Viernes => "Viernes",
        DiaSemana.Sabado => "Sábado",
        DiaSemana.Domingo => "Domingo",
        _ => dia.ToString()
    };

    public static string ToDisplay(this MetodoPago metodo) => metodo switch
    {
        MetodoPago.Efectivo => "Efectivo",
        MetodoPago.Transferencia => "Transferencia",
        MetodoPago.Debito => "Débito",
        MetodoPago.Credito => "Crédito",
        MetodoPago.Otro => "Otro",
        _ => metodo.ToString()
    };
}
