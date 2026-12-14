# Design

## Context

El repositorio está vacío: solo tiene el enunciado y DECISIONES.md. El motivo del cambio está en proposal.md (sección Why), los requisitos en `specs/` y los supuestos S-01 a S-13 en proposal.md. Tres restricciones condicionan el diseño:

- El GET debe ser acotado: con un p95 ≤ 300 ms y 3.000 movimientos, no puede recorrer la historia, que fue la causa del 504 en la v1.
- El POST debe ser atómico, sin doble gasto con 40 tabletas e idempotente durante 24 h.
- Todo debe ejecutarse localmente con un solo comando de pruebas.

Entorno de la máquina: .NET SDK 10.0.405 (predeterminado), Docker 29 con motor Linux y Compose v5, y Node 22 (para React en la Parte 2).

## Goals / Non-Goals

**Goals:**
- El saldo se lee de un estado materializado (los puntos restantes de cada lote); tránsito y vencimiento se evalúan contra "ahora" en cada lectura, sin tarea batch.
- Reglas de dominio en funciones puras, usadas igual por la API y por la carga inicial.
- Una sola transacción por redención, con defensas en la base (CHECK, PK y triggers de inmutabilidad).
- Un reloj inyectable (`TimeProvider`) para reproducir el 19 de noviembre de forma determinista.

**Non-Goals:**
- Pantalla en React, caché del cliente y cierre de sesión a los 60 s (Parte 2, en un cambio aparte). Esta API solo deja CORS configurable para el origen del cliente.
- La tarea de vencimiento: no hace falta, porque el vencimiento se calcula al leer.
- Identidad corporativa real, gestión de catálogo y abono de lotes en tiempo real.

## Decisions

### D1. Stack (supuesto S-13)
**Elegido:**

| Pieza | Elección |
|---|---|
| API | ASP.NET Core 10 con Minimal APIs |
| Acceso a datos | EF Core 10 con Npgsql y `EFCore.NamingConventions` (snake_case) |
| Base de datos | PostgreSQL 17 en Docker |
| Ejecución local | `docker compose` con los servicios `db` y `api` (`web` en la Parte 2) |
| Pruebas | xUnit, `WebApplicationFactory`, Testcontainers.PostgreSql y `FakeTimeProvider` |
| Rendimiento | k6 en un contenedor |

- **Alternativa: SQLite.** Ejecuta sin Docker, pero tiene un único escritor y no permite mostrar bloqueo de filas real ni varias instancias de la API.
- **Alternativa: SQL Server en Docker.** Es equivalente, pero la imagen es más pesada y arranca más lento en las pruebas.
- **Por qué:** es el stack de la máquina y el aprobado (S-13). PostgreSQL ofrece `FOR UPDATE`, `ON CONFLICT` y `CREATE DATABASE … TEMPLATE`, que simplifican la concurrencia y las pruebas aisladas.

### D2. Acceso a datos: EF Core, con SQL explícito en los pasos críticos
- **Mapeo, migraciones y consultas de lectura:** EF Core (`AsNoTracking` y proyecciones).
- **Los tres pasos de concurrencia** usan lo que EF Core no expresa o lo que conviene ver explícito:
  - Idempotencia: `ExecuteSqlInterpolatedAsync("INSERT … ON CONFLICT DO NOTHING")`.
  - Bloqueo de la asesora: `FromSql($"SELECT … FOR UPDATE")`.
  - Existencias condicionales: `ExecuteUpdateAsync` con un `Where(existencias >= cantidad)`, que devuelve las filas afectadas.
- **Transacción explícita** con `Database.BeginTransactionAsync()`. No se activa la estrategia de reintentos de Npgsql, porque es incompatible con transacciones abiertas por el usuario si no se envuelven, y un reintento automático a mitad de la redención es justo lo que no se quiere.
- **Alternativa: Dapper con SQL.** Es más explícito, pero hay que mantener el mapeo y las migraciones a mano. Se descartó por preferencia del equipo.

### D3. Estructura de la solución
```
src/Lumina.Api/          Program.cs, Endpoints/, Auth/, Validacion/
src/Lumina.Dominio/      funciones puras, sin dependencias
src/Lumina.Datos/        DbContext, entidades, migraciones, Semilla
tests/Lumina.Dominio.Tests/
tests/Lumina.Api.Tests/  WebApplicationFactory + Testcontainers
tools/EmitirToken/       CLI de tokens de sesión simulada
perf/                    script k6 y semilla sintética
docker-compose.yml, Dockerfile (multi-stage, sdk:10.0 → aspnet:10.0)
```
El dominio no conoce HTTP ni EF. Sus funciones puras son:
- `VencimientoDe(campanaOrigen, calendario)`: cierre de la campaña con `orden + 6`. Falla si el calendario no la contiene.
- `EstadoLote(lote, ahora)`: `EnTransito` si `ahora < disponible_desde`; `Vencido` si `ahora > vence`; `Disponible` en otro caso.
- `Saldo(lotes, ahora)`: `{disponible, en_transito[], por_vencer[]}`.
- `PlanConsumo(lotes, puntos, ahora)`: ordena los lotes disponibles con restante > 0 por `(vence, abonado_en, codigo)` y los toma en ese orden hasta cubrir los puntos. Devuelve los consumos, o `Insuficiente` si no alcanza.
- `EsActiva(asesora, calendario, ahora)`: toma las dos campañas con `cierre < ahora` de mayor orden y devuelve verdadero si `orden(ultima_facturada) ≥ orden(penúltima cerrada)`.

### D4. Modelo de datos (PostgreSQL)
Los instantes son `timestamptz`. Npgsql exige `DateTimeOffset` en UTC al escribir, así que se convierten a UTC al guardar y a `-05:00` al serializar; Colombia no tiene horario de verano.

| Tabla | Columnas clave | Defensas |
|---|---|---|
| `campana` | codigo PK, orden UNIQUE, inicio, cierre | — |
| `asesora` | codigo PK, centro, ultima_campana_facturada | Fila usada como candado por asesora |
| `premio_centro` | (campana, centro, premio) PK, descripcion, puntos_unidad, existencias | `CHECK existencias >= 0` |
| `lote` | codigo PK, asesora, campana_origen, puntos, restante, abonado_en, disponible_desde, vence | `CHECK 0 <= restante <= puntos`; índice `(asesora, vence)` |
| `redencion` | id PK (`'RD-' \|\| lpad(nextval(seq), 6, '0')`), asesora, centro NULL, canal, premio, cantidad, puntos, saldo_disponible, fecha_hora | índice `(asesora, fecha_hora DESC)`; trigger PL/pgSQL que impide UPDATE y DELETE |
| `consumo` | (redencion_id, lote) PK, puntos, vence | trigger que impide UPDATE y DELETE |
| `idempotencia` | (asesora, clave) PK, hash_cuerpo, respuesta_json jsonb NULL, creada_en | — |

- Los CHECK se declaran con `HasCheckConstraint`, la secuencia con `HasSequence` y los triggers con `migrationBuilder.Sql` en la migración `Inicial`.
- Al arrancar se ejecuta `Database.MigrateAsync()` y luego la semilla si la base está vacía.
- **Alternativa: `EnsureCreated`.** Se descartó porque no deja historia de esquema para la extensión de C-18.

### D5. Flujo del POST, todo en una transacción
1. Fuera de la transacción: autenticar (401), verificar el rol (403), validar el cuerpo y la clave (400), calcular `hash = SHA-256(JSON canónico {premio, cantidad})` y resolver la campaña vigente con `TimeProvider`.
2. `BEGIN` (READ COMMITTED).
3. `INSERT INTO idempotencia (asesora, clave, hash_cuerpo, creada_en) VALUES (…) ON CONFLICT DO NOTHING`.
   - Si no inserta ninguna fila, la clave ya existe: se lee. Si tiene menos de 24 h y el mismo hash → `ROLLBACK` y se devuelve `respuesta_json`. Si tiene otro hash → 400. Si tiene 24 h o más, se borra y se vuelve a insertar.
   - Si otra transacción insertó la misma clave y no ha terminado, este `INSERT` **espera** a que termine. Así, dos reenvíos simultáneos nunca generan dos redenciones.
4. `SELECT … FROM asesora WHERE codigo = :a FOR UPDATE`. Serializa las redenciones de la misma asesora, de modo que sus lotes no se leen ni se gastan dos veces.
5. Si `EsActiva` es falso → `ROLLBACK`, 409 `ASESORA_INACTIVA`.
6. `ExecuteUpdateAsync`: `existencias = existencias - :cant WHERE campana=:vig AND centro=:centro AND premio=:p AND existencias >= :cant`. Si afecta 0 filas → `ROLLBACK`, 409 `SIN_EXISTENCIAS`. En READ COMMITTED, PostgreSQL reevalúa el `WHERE` después de esperar el candado de la fila, así que dos asesoras no pueden llevarse la misma unidad.
7. Cargar los lotes de la asesora (con seguimiento) y aplicar `PlanConsumo`. Si es `Insuficiente` → `ROLLBACK`, 409 `SALDO_INSUFICIENTE`.
8. Descontar `restante` en los lotes y agregar la redención con sus consumos. `SaveChangesAsync`, y luego actualizar `idempotencia.respuesta_json` con la respuesta 201.
9. `COMMIT`. Ante cualquier excepción, `ROLLBACK` y 500 sin cambios (incluida la fila de idempotencia, que desaparece).

**Orden de candados fijo** (idempotencia → asesora → premio_centro): no hay deadlocks.

**Por qué el 409 no se guarda en idempotencia (S-07):** se pierde con el `ROLLBACK`, y guardarlo aparte rompe la regla de una sola transacción. Un reintento se vuelve a evaluar y nunca duplica.

**Descartado:** `SERIALIZABLE` con reintentos, porque obliga a reintentar en el servidor y hace más difícil explicar los 409; y bloqueo optimista con `xmin`, que da más conflictos en el pico de la mañana.

### D6. GET acotado
Hace dos consultas `AsNoTracking`: los lotes de la asesora con `restante > 0 AND vence >= ahora` (índice `(asesora, vence)`), y las 10 redenciones más recientes proyectadas con sus consumos (`OrderByDescending(fecha_hora).Take(10)` con `AsSplitQuery`). `Saldo()` hace el resto en memoria. El costo depende de los lotes vigentes (a lo sumo unos 7 por la regla de vencimiento) y de 10 redenciones, no de la historia.

**Descartado:** guardar un saldo agregado por asesora. Duplica la verdad y no resuelve tránsito ni vencimiento, que dependen de "ahora".

### D7. Contrato HTTP en ASP.NET
- **Nombres:** JSON con `JsonNamingPolicy.SnakeCaseLower`, que produce `disponible_desde`, `saldo_disponible`, etc. Las fechas se serializan como `DateTimeOffset` con desfase `-05:00`.
- **Validación propia, sin `ProblemDetails`:** el cuerpo se lee como `JsonElement` para validar tipos sin que falle el enlace de datos. Así `"cantidad": "2"` y `1.5` responden 400 con la forma `{errores:[{campo, mensaje}]}` del contrato. Un JSON mal formado responde 400 con `campo: "cuerpo"`.
- **404 uniforme:** un único `Results.NotFound()` con el mismo cuerpo, tanto para lo prohibido como para lo inexistente.

### D8. Autorización y privacidad
- La sesión simulada es un JWT HS256 con `sub`, `rol`, `centro` y `exp`. Se valida con `Microsoft.AspNetCore.Authentication.JwtBearer` y una clave simétrica que viene de la configuración (`Sesion__Secreto`, variable de entorno). Los tokens se emiten con `dotnet run --project tools/EmitirToken -- AS-10233 ASESORA CS-PEI`; no hay endpoint de login. Cómo entraría la identidad corporativa real va en DECISIONES.md.
- En el GET, ASESORA puede consultar si `codigo == sub`, y AUXILIAR_CENTRO si `asesora.centro == centro`. En cualquier otro caso responde el mismo 404 que un código inexistente. En el POST, solo la política `rol == ASESORA` llega al flujo; las demás reciben 403.
- Los logs registran el id de la petición, la ruta, el código HTTP y la duración; no registran saldos ni cuerpos (Ley 1581).

### D9. Datos iniciales (spec `datos-iniciales`)
`Semilla.CargarAsync` inserta el calendario, los premios, las asesoras y los lotes calculando `disponible_desde` y `vence` con el dominio. Después reproduce las 2 redenciones históricas en orden de fecha con `PlanConsumo(lotes, puntos, fecha)`, sin validar actividad ni existencias (S-05). Con el teléfono, `centro` queda en null (S-06). Se ejecuta al arrancar si la base está vacía y en la base plantilla de las pruebas.

### D10. Estrategia de pruebas
- **Un solo comando:** `dotnet test`, con Docker en marcha. Testcontainers levanta `postgres:17-alpine` una vez por ejecución (colección compartida de xUnit).
- **Base plantilla:** se crea `semilla`, se migra, se siembra, se limpia el pool (`NpgsqlConnection.ClearAllPools()`) y cada clase de prueba que necesita aislamiento crea `CREATE DATABASE t_<guid> TEMPLATE semilla`, que tarda milisegundos.
- **Unitarias de dominio** (`Lumina.Dominio.Tests`, sin Docker): vencimientos de los 10 lotes, bordes de 48 h y del cierre (S-01, S-02), orden del consumo con desempate (S-03) y actividad con C-16, C-15 y C-14.
- **Guion del 19 de noviembre** (`Secuencia19NovTests`):
  - Es **un solo `[Fact]`**, porque xUnit no garantiza el orden entre `[Fact]` separados.
  - Usa una base clonada una sola vez, sin reinicio, y un paso por solicitud (`await Paso("S1", …)`) con mensajes de fallo que nombran el paso.
  - Antes de cada solicitud, `FakeTimeProvider.SetUtcNow` fija la hora (08:10, 08:14, 08:30, 08:31, 08:45, 09:02 y 09:20 del 2026-11-19, `-05:00`).
  - Las claves son GUID fijos (K1 a K6) y S7 reutiliza K2 con el mismo cuerpo.
  - En cada paso se verifica el código HTTP y el cuerpo esperados, el estado de lotes y existencias (leído con el `DbContext` de la prueba) y el número de redenciones.
  - En cada 409 se compara una instantánea de lotes, existencias y redenciones antes y después: deben ser idénticas.
  - Se intercalan GET de control: 08:12 (2100); después de S2 (300, `por_vencer` solo L-2); tras S7, 3 redenciones recientes.
  - Al final se verifica el "Estado final tras S7".
- **Bordes**, cada uno con una base nueva desde la plantilla: 400 por campo (incluidos `"2"` y `1.5`), 401, 403, 404 por rol y centro, clave con otro cuerpo, clave con más de 24 h, tope de 10 recientes, y carreras con `Task.WhenAll` sobre el `HttpClient` de la fábrica.
- **Falla a mitad de la transacción:** la interfaz `IPuntoDeFalla` es un no-op en producción y en la prueba se reemplaza con `ConfigureTestServices` para lanzar una excepción después del paso 6.
- **Rendimiento:**
  - `docker compose --profile perf run --rm k6` ejecuta `perf/saldo-y-redencion.js` contra la API en compose.
  - Antes se carga `perf/semilla-perf.sql`: una asesora sintética con 3.000 movimientos equivalentes (120 lotes, la mayoría consumidos o vencidos, y alrededor de 1.200 redenciones con consumos).
  - Los umbrales de k6 son `p(95)<300` para el GET y `p(95)<500` para el POST con 40 usuarios virtuales. k6 termina con código ≠ 0 si se superan.

## Risks / Trade-offs

- [Las pruebas de integración requieren Docker en marcha] → El README lo indica como requisito previo; las unitarias de dominio corren sin Docker.
- [EF Core puede ocultar el SQL crítico] → Los tres pasos de concurrencia van con SQL o `ExecuteUpdate` explícitos y las pruebas de carrera los cubren. Se activa el log de comandos SQL en Development para revisarlos.
- [`FakeTimeProvider` no afecta a `now()` de PostgreSQL] → Ninguna regla usa `now()` de la base; todas las horas vienen del `TimeProvider`.
- [La semilla usa la misma función `PlanConsumo` que se prueba] → Las pruebas verifican valores literales (L-1 = 200, etc.), no recalculados.
- [Un 409 no se repite por idempotencia: un reintento después de reponer existencias puede salir bien] → Es aceptable y nunca duplica. Queda en DECISIONES.md.
- [La equivalencia entre los "movimientos" de la v1 y las filas del nuevo modelo es interpretativa] → Se documenta la composición de la asesora sintética.

## Migration Plan

No aplica: es un sistema nuevo y la v1 sigue en paralelo. `docker compose up` levanta `db` y `api`, y la API migra y siembra al arrancar. Para volver atrás: `docker compose down -v`.
