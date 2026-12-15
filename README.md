# Lumina Puntos: saldo y redención (CS-PEI)

Corte vertical de Puntos Lumina: API para consultar el saldo de una asesora y registrar la redención de un premio, con persistencia en PostgreSQL. Las decisiones están en [DECISIONES.md](DECISIONES.md) y los escenarios del enunciado están escritos como pruebas automáticas (ver "Probar").

## Requisitos previos

- .NET SDK 10.0.405 o superior en la banda 10.0.4xx (ver `global.json`).
- Docker en marcha (motor Linux). Lo usan la ejecución y las pruebas de integración (Testcontainers).
- Node.js 22 LTS (o 20.19+) con npm, para la pantalla de la tableta (`web/`).

## Instalar

```bash
dotnet restore
dotnet tool restore          # dotnet-ef, para migraciones
npm --prefix web install     # dependencias de la tableta
```

## Ejecutar

Todo en contenedores (API + PostgreSQL con volumen):

```bash
docker compose up -d --build
# Swagger:  http://localhost:8080/swagger
# Salud:    http://localhost:8080/health
```

Para desarrollo: la base en Docker y la API local.

```bash
docker compose up -d db
dotnet run --project src/Lumina.Api      # http://localhost:5125/swagger
```

Al arrancar, la API aplica las migraciones y carga los datos de la sección 4.1 si la base está vacía. Para empezar de cero: `docker compose down -v`.

### Sesión simulada (tokens)

El contrato no tiene endpoint de login. Los tokens se emiten con la herramienta de línea de comandos (o, solo en Development, con `POST /dev/sesion`, que usa la tableta):

```bash
dotnet run --project tools/EmitirToken -- AS-10233 ASESORA CS-PEI
dotnet run --project tools/EmitirToken -- AUX-PEI-01 AUXILIAR_CENTRO CS-PEI
```

En Swagger, pulsa **Authorize** y pega el token.

Ejemplo con curl:

```bash
TOKEN=$(dotnet run --project tools/EmitirToken -- AS-10233 ASESORA CS-PEI)
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/asesoras/AS-10233/puntos
curl -X POST http://localhost:8080/api/v1/redenciones \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -H "Idempotency-Key: 3f2b8c1e-9d4a-4f6b-8e2a-1c5d7e9f0a3b" \
  -d '{"premio":"PR-205","cantidad":2}'
```

### Reloj de demostración

Los datos de 4.1 son del 19 de noviembre de 2026 (campaña C-17). Para que la demostración funcione en cualquier fecha, en **Development** la API arranca el **19-nov-2026 a las 08:00** y avanza en tiempo real (`Reloj__Inicio`, ya configurado en `docker-compose.yml` y en el perfil de `dotnet run`). Fuera de Development siempre usa el reloj del sistema. Para usar el reloj real en compose: `RELOJ_INICIO= docker compose up -d`.

Asesoras para probar (valores con los datos iniciales):

| Código | Qué muestra |
|---|---|
| AS-10233 | 2.100 disponibles, 700 en tránsito (L-4) y redenciones anteriores |
| AS-20418 | 1.050 disponibles |
| AS-31507 | 820 disponibles |
| AS-40962 | Inactiva: al redimir, 409 `ASESORA_INACTIVA` |
| AS-45110 | Es de CS-MZL: el auxiliar de CS-PEI recibe 404 al consultarla |

Cada redención queda guardada. Para volver a los datos iniciales: `docker compose down -v` y levantar de nuevo.

## Probar (un solo comando)

Todo (dominio, API y cliente web), con Docker en marcha:

```bash
./probar.sh        # Linux/macOS/Git Bash
.\probar.ps1       # Windows PowerShell
```

Solo el backend: `dotnet test`. Solo el cliente: `npm --prefix web test`.

- `tests/Lumina.Puntos.Tests`: reglas puras del dominio (vencimiento, tránsito, consumo, actividad). No necesitan Docker.
- `tests/Lumina.Api.Tests`: la API real contra PostgreSQL real (Testcontainers), con:
  - el guion S1 a S7 del 19 de noviembre;
  - bordes: 400, 401, 403, 404, idempotencia y 24 h;
  - carreras de concurrencia;
  - una falla inyectada a mitad de la transacción;
  - inmutabilidad y restricciones de la base;
  - la medición de rendimiento del GET.

## Estructura

```
src/Lumina.Api/            host: Program, Swagger, salud, migraciones, semilla
src/Lumina.Compartido/     núcleo: DbContext único, IModulo, sesión simulada, contrato Redencion, hora de Colombia
src/Modulos/Lumina.Puntos/       Dominio/ (reglas puras) · Datos/ · ConsultarSaldo/ (slice GET)
src/Modulos/Lumina.Redenciones/  Datos/ · Redimir/ (slice POST) · Consultas/
tests/                     pruebas unitarias y de integración
tools/EmitirToken/         emisor de tokens de la sesión simulada
```

Es un monolito modular con vertical slices: cada caso de uso vive en su carpeta (endpoint, validación, datos y respuesta).

## Pantalla de la tableta (`web/`, React + Vite + TypeScript)

```bash
docker compose up -d db
dotnet run --project src/Lumina.Api      # API en Development en :5125 (expone /dev/sesion solo en Development)
npm --prefix web run dev                 # http://localhost:5173 (proxy a la API: sin CORS)
```

Ingresa como asesora (por ejemplo `AS-20418`) o como auxiliar del centro. Pruebas del cliente, con la revisión automática de accesibilidad (axe) incluida:

```bash
cd web && npm test
```
