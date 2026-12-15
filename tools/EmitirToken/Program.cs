using Lumina.Compartido.Seguridad;

// Uso: dotnet run --project tools/EmitirToken -- <usuario> <ASESORA|AUXILIAR_CENTRO> <centro> [horas]
// El secreto sale de la variable Sesion__Secreto; si no existe, usa el de desarrollo (appsettings.Development.json).
const string SecretoDesarrollo = "lumina-dev-secreto-solo-local-no-usar-en-produccion-2026";

if (args.Length < 3 || args[1] is not (Roles.Asesora or Roles.AuxiliarCentro))
{
    Console.Error.WriteLine("Uso: EmitirToken <usuario> <ASESORA|AUXILIAR_CENTRO> <centro> [horas]");
    Console.Error.WriteLine("Ej.: EmitirToken AS-10233 ASESORA CS-PEI");
    return 1;
}

var horas = args.Length > 3 && int.TryParse(args[3], out var h) ? h : 8;
var secreto = Environment.GetEnvironmentVariable("Sesion__Secreto") ?? SecretoDesarrollo;
Console.WriteLine(SesionSimulada.EmitirToken(secreto, args[0], args[1], args[2], DateTime.UtcNow.AddHours(horas)));
return 0;
