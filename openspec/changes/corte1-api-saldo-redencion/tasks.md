# Tasks

## 1. Base del proyecto

- [ ] 1.1 Inicializar Git, `global.json` fijado al SDK 10.0.405 y la solución `Lumina.sln` con `src/Lumina.{Api,Dominio,Datos}`, `tests/Lumina.{Dominio,Api}.Tests` y `tools/EmitirToken`; verificar que `dotnet build` y `dotnet test` (sin pruebas) terminan sin error
- [ ] 1.2 Agregar los paquetes (Npgsql.EntityFrameworkCore.PostgreSQL 10, EFCore.NamingConventions, JwtBearer, xUnit, Testcontainers.PostgreSql, Microsoft.Extensions.TimeProvider.Testing) y registrar `TimeProvider.System` en la API; verificar que `dotnet restore` termina sin error
- [ ] 1.3 Crear `docker-compose.yml` (con `db` postgres:17 y `api` desde un `Dockerfile` multi-stage) y la herramienta local `dotnet-ef`; verificar que `docker compose up -d db` queda saludable

## 2. Dominio puro (spec saldo-puntos y redencion-premios)

- [ ] 2.1 Implementar `VencimientoDe` y el cálculo de `disponible_desde`; verificar con pruebas que los 10 lotes de 4.1 dan los vencimientos del escenario "Fechas de vencimiento derivadas" y que L-4 queda disponible desde 2026-11-20T15:00-05:00
- [ ] 2.2 Implementar `EstadoLote` y `Saldo`; verificar los bordes de 14:59:59/15:00:00 (S-02) y de 23:59:59/00:00 (S-01), y que AS-10233 tiene 2100 disponibles a las 08:10 del 19 de noviembre
- [ ] 2.3 Implementar `PlanConsumo` con el orden `(vence, abonado_en, codigo)`; verificar que 1800 puntos dan L-3 1300 + L-2 500, que un empate se decide por abono y luego por código (S-03), y que 2400 da `Insuficiente`
- [ ] 2.4 Implementar `EsActiva`; verificar que, al 2026-11-19, AS-10233, AS-20418 y AS-31507 están activas y AS-40962 no

## 3. Persistencia y datos iniciales (spec datos-iniciales)

- [ ] 3.1 Crear el `DbContext` con snake_case, las entidades, `HasCheckConstraint`, `HasSequence` para `RD-000001` y la migración `Inicial` con los triggers PL/pgSQL de inmutabilidad; verificar con pruebas sobre Testcontainers que un UPDATE o DELETE sobre `redencion` o `consumo` falla y que dejar `existencias` o `restante` en negativo falla
- [ ] 3.2 Implementar el fixture de pruebas: un contenedor compartido, la base plantilla `semilla` y la clonación `CREATE DATABASE … TEMPLATE`; verificar que dos clases de prueba obtienen bases independientes
- [ ] 3.3 Implementar `Semilla.CargarAsync` con los datos de 4.1 y la reproducción de las 2 redenciones históricas (S-05, S-06), ejecutada al arrancar si la base está vacía; verificar los escenarios "Conteos tras la carga" (7470 puntos), "Consumos derivados" (L-1 = 200) y "Dos cargas iguales"

## 4. Sesión y GET de saldo (spec saldo-puntos)

- [ ] 4.1 Configurar JwtBearer HS256 (`sub`, `rol`, `centro`, `exp`) con el secreto en la configuración, el helper de tokens de prueba y `tools/EmitirToken`; verificar que responde 401 sin token, con firma inválida o con el token vencido
- [ ] 4.2 Implementar `GET /api/v1/asesoras/{codigo}/puntos` según el contrato 4.2 (snake_case, fechas con `-05:00` y `calculado_en` tomado de `TimeProvider`, consultas `AsNoTracking`); verificar el escenario "Forma de la respuesta" y los valores de AS-10233, AS-31507 y AS-40962
- [ ] 4.3 Implementar la visibilidad por rol y centro con un 404 idéntico; verificar los escenarios "Asesora consulta a otra" y "Auxiliar de CS-PEI" (AS-45110 responde 404) y el tope de 10 redenciones recientes

## 5. POST de redención (spec redencion-premios)

- [ ] 5.1 Implementar la verificación del rol (403) y la validación sobre `JsonElement` con la forma de error del contrato, sin `ProblemDetails` (400 por campo; `"2"`, `1.5`, 0 y 4; premio fuera del catálogo vigente del centro; `Idempotency-Key` ausente o que no es UUID); verificar esos escenarios
- [ ] 5.2 Implementar el flujo transaccional de D5 (`INSERT … ON CONFLICT` de idempotencia, `FOR UPDATE` de la asesora, `ExecuteUpdateAsync` condicional de existencias, `PlanConsumo`, `SaveChanges` y la respuesta guardada), sin estrategia de reintentos y con el orden de S-04; verificar los escenarios "Redención exitosa", "Inactiva y sin existencias" y "Suma de consumos"
- [ ] 5.3 Agregar `IPuntoDeFalla` (no-op en producción) y reemplazarlo en la prueba con `ConfigureTestServices`; verificar el escenario "Falla a mitad de la escritura" (responde 500 y la instantánea queda idéntica, sin fila de idempotencia)
- [ ] 5.4 Implementar la idempotencia de 24 h asociada a la asesora; verificar los escenarios "Reenvíos simultáneos" (`Task.WhenAll`, un solo id) y "Misma clave, otro cuerpo", y que una clave de más de 24 h se trata como nueva
- [ ] 5.5 Verificar la concurrencia con `Task.WhenAll`: los escenarios "Carrera por la última unidad" y "Carrera por los mismos puntos" dan exactamente un 201 y no queda nada en negativo

## 6. Guion del 19 de noviembre

- [ ] 6.1 Escribir `Secuencia19NovTests` como un solo `[Fact]` sobre una base clonada una vez, sin reinicios, con los pasos `Paso("S1"…"S7")`, `FakeTimeProvider.SetUtcNow` por paso y las claves K1 a K6 (S7 reutiliza K2); verificar que S1 a S7 dan exactamente lo indicado en el Requirement "Secuencia del 19 de noviembre"
- [ ] 6.2 Agregar al guion la instantánea antes y después de cada 409 (S1, S4 y S5), los GET de control (08:12 con 2100; después de S2 con 300 y `por_vencer` solo con L-2) y la verificación del "Estado final tras S7"; verificar con `dotnet test` en verde

## 7. Rendimiento y documentación

- [ ] 7.1 Crear `perf/semilla-perf.sql` (una asesora con 3.000 movimientos equivalentes) y `perf/saldo-y-redencion.js` (k6 con umbrales `p(95)<300` para el GET y `p(95)<500` para el POST con 40 usuarios virtuales), con el perfil `perf` en compose; verificar que `docker compose --profile perf run --rm k6` se ejecuta y registrar los resultados
- [ ] 7.2 Escribir README.md con los requisitos previos (.NET 10 SDK y Docker), cómo levantar (`docker compose up`), probar (`dotnet test`), medir (perfil `perf`) y emitir tokens (`tools/EmitirToken`); verificar que cada comando funciona tal como está escrito
- [ ] 7.3 Pasar a DECISIONES.md los supuestos S-01 a S-13 y las decisiones D1 a D10 con sus alternativas (incluidas EF Core frente a Dapper y PostgreSQL frente a SQLite) y la hora de fin de la Parte 1; verificar que cada entrada tiene el formato de la sección 8 del enunciado

## Workflow follow-up

- Hacer commits pequeños por grupo de tareas (la historia de commits se revisa).
- La pantalla en React (Parte 2) va en un cambio OpenSpec aparte, que consume esta API.
- Archivar el cambio cuando se cierre la Parte 1.
