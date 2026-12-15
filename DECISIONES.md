# Registro de decisiones — DS-FS-20261119-ohe7
Inicio: 2026-12-14 18:01 (hora de Colombia, UTC-5) · Fin de la Parte 1: 19:10 · Fin: 19:49

## Supuestos
| # | Supuesto | Por qué lo asumí | Qué cambiaría si es falso |
|---|---|---|---|
| S-01 | Un lote vence al final del minuto de cierre: es válido hasta el domingo a las 23:59:59-05:00 inclusive y está vencido desde el lunes a las 00:00. | El calendario dice "cierre domingo 23:59" y la siguiente campaña empieza el lunes a las 00:00. Así no queda ningún hueco entre campañas. | Cambia el borde de la prueba de vencimiento. |
| S-02 | Un lote está disponible desde el abono + 48 h exactas, inclusive. | El glosario dice "48 horas después de su abono". Tomo el instante exacto, sin redondear al día. | Cambia el borde de la prueba de tránsito. |
| S-03 | Si dos lotes vencen a la vez, primero se consume el de abono más antiguo y, si siguen empatados, el de menor código. | El enunciado no define el desempate y la salida (`consumos`) debe ser determinista. | Solo cambia el orden de `consumos`. |
| S-04 | Orden de verificación del POST: 401 → 403 → 400 de forma (cuerpo y clave) → idempotencia → 400 de catálogo (premio no vigente en el centro) → `ASESORA_INACTIVA` → `SIN_EXISTENCIAS` → `SALDO_INSUFICIENTE`. | Va de lo más barato y general (sesión, forma) a lo más caro y específico (saldo). Es coherente con S4: tiene saldo, pero no hay unidades. | Cambia el código que se devuelve cuando hay varias fallas a la vez. |
| S-05 | Las redenciones anteriores se cargan aplicando el mismo consumo por vencimiento en su fecha, sin validar actividad ni existencias. L-1 queda con 200 puntos, que vencen el 8 de noviembre. | 4.1 no dice de qué lotes salieron y el catálogo de C-16 no se carga. Uso la misma regla que en producción. | Si soporte trae los consumos reales, se cargan esos. |
| S-06 | La redención por línea telefónica se guarda con `centro: null`. | La línea no es un centro de servicio, e inventar un código de centro ensuciaría la regla de visibilidad por centro. | Usar un centro ficticio, por ejemplo `LINEA`. |
| S-07 | Solo se guarda la respuesta 201 asociada a la clave de idempotencia, en la misma transacción. Un 409 no deja rastro. | Guardar el 409 obligaría a escribir fuera de la transacción que se revierte. Un reintento se reevalúa y nunca duplica. | Habría que persistir los 409 aparte. |
| S-08 | La clave se asocia a la asesora. Si llega con otro cuerpo, responde 400 en `Idempotency-Key`. Pasadas 24 h, la clave se puede reutilizar. | El contrato solo define 400, 403 y 409, y la clave "vale 24 horas" (sección 6). | Otro código, por ejemplo 422, que no está en el contrato. |
| S-09 | Sin token o con un token inválido, responde 401. | El contrato no lo define y es el estándar HTTP. | — |
| S-10 | `por_vencer` lista solo los lotes disponibles con puntos restantes, ordenados por vencimiento. Los lotes en tránsito van solo en `en_transito`. | Evita contar dos veces el mismo lote en la pantalla. | Cambia la forma del GET. |
| S-11 | El id de la redención es legible y secuencial (`RD-000001`). | La pantalla lo muestra como "número de redención" a personas que pueden dictarlo por teléfono. | Usar un UUID. |
| S-12 | La asesora y el auxiliar se identifican por el token. El cuerpo del POST no lleva asesora. | Nadie puede redimir a nombre de otra persona (Ley 1581 y seguridad). | — |
| S-13 | El stack aprobado es .NET 10 (SDK 10.0.405), ASP.NET Core, EF Core 10, PostgreSQL 17 en Docker y React en la Parte 2. | Es el stack instalado en la máquina y el del equipo. | Se cambia el adaptador o el lenguaje; las reglas y las specs no cambian. |
| S-14 | Si la última campaña facturada es la campaña en curso, la asesora se considera activa. | La regla existe para excluir asesoras dormidas, y quien factura hoy no lo está. 4.1 solo trae la "última campaña con pedido facturado", así que no se puede saber si también facturó en las dos últimas cerradas. | Sería inactiva hasta que cierre la campaña en curso. La solución de fondo es guardar el historial de campañas facturadas, no solo la última. Ninguna asesora de los datos cae en este caso. |

## Decisiones

### D-01 Plataforma: .NET 10 con ASP.NET Core Minimal APIs
- **Tema:** stack
- **Contexto:** se necesita una API con dos endpoints, transacciones con bloqueo real y pruebas de integración, ejecutable localmente.
- **Alternativas consideradas:**
  - **Node + TypeScript (Fastify):** comparte lenguaje con el front, pero es menos tipado en el acceso a datos y no es el stack del equipo.
  - **ASP.NET Core con controladores MVC:** es más ceremonia (clases, atributos y filtros) para solo dos endpoints.
  - **Minimal APIs:** cada endpoint queda junto a su slice, sin capas de enrutamiento intermedias.
- **Decisión:** .NET 10 (LTS) con Minimal APIs.
- **Por qué:** es LTS, está aprobado (S-13) y Minimal APIs encaja con los vertical slices: el endpoint vive dentro de la carpeta de su caso de uso.
- **Consecuencias y trade-offs:** el front (React) usa otro lenguaje, así que la validación se duplica en las dos capas con las mismas reglas. Lo acepto porque el enunciado exige validación en cliente y servidor de todas formas.
- **Dónde se ve:** `global.json`, `src/Lumina.Api/Program.cs`.

### D-02 Base de datos: PostgreSQL 17 en Docker
- **Tema:** datos
- **Contexto:** con 40 tabletas concurrentes, dos redenciones no pueden gastar los mismos puntos ni la misma unidad (sección 6).
- **Alternativas consideradas:**
  - **SQLite:** corre sin Docker, pero tiene un único escritor, no permite mostrar bloqueo de filas real y no escala a varias instancias de la API.
  - **SQL Server en Docker:** es equivalente en garantías, pero la imagen es más pesada y lenta de arrancar en las pruebas.
  - **PostgreSQL:** ofrece `SELECT … FOR UPDATE`, `INSERT … ON CONFLICT` y `CREATE DATABASE … TEMPLATE`.
- **Decisión:** PostgreSQL 17 (`postgres:17-alpine`).
- **Por qué:** sus primitivas resuelven directamente la concurrencia y la idempotencia del POST, y la clonación por plantilla da pruebas aisladas en milisegundos.
- **Consecuencias y trade-offs:** las pruebas de integración y la ejecución requieren Docker en marcha (queda en el README). Fijo la versión 17 en lugar de 18 porque la 18 cambió la ruta de datos de la imagen.
- **Dónde se ve:** `docker-compose.yml`, `tests/Lumina.Api.Tests/Infraestructura/PostgresFixture.cs`.

### D-03 Arquitectura: monolito modular
- **Tema:** arquitectura
- **Contexto:** hay dos capacidades (saldo y redención), un único equipo y una carga de unas 9.000 redenciones por día. El enunciado pide dejar el corte extensible (máximo por asesora desde C-18).
- **Alternativas consideradas:**
  - **Microservicios (saldo y redención):** la redención necesita leer y escribir lotes y existencias en la misma transacción. Separarlos obliga a sagas o a consistencia eventual justo donde el negocio exige consistencia fuerte. Además suma red y despliegue.
  - **Monolito en capas sin módulos:** es simple, pero no marca fronteras y el acoplamiento crece sin control.
  - **Monolito modular:** se despliega como una sola unidad, con fronteras explícitas entre módulos.
- **Decisión:** monolito modular con dos módulos, **Puntos** (calendario, asesoras, lotes y reglas de saldo) y **Redenciones** (premios por centro, redenciones, consumos e idempotencia), más un núcleo compartido.
- **Por qué:** mantiene la transacción ACID local que exige la sección 6 y deja fronteras que permitirían extraer un módulo si algún día hiciera falta.
- **Consecuencias y trade-offs:** Redenciones depende de la API pública de Puntos (reglas de consumo). La dependencia es en una sola dirección; Puntos no conoce a Redenciones.
- **Dónde se ve:** `src/Modulos/`, `src/Lumina.Compartido/Modulos/IModulo.cs`.

### D-04 Organización interna: vertical slices por caso de uso
- **Tema:** patrón
- **Contexto:** cada endpoint tiene su validación, su consulta y su forma de respuesta. Un desarrollador junior debe poder extender el corte sin ayuda (GUIA-EXTENSION).
- **Alternativas consideradas:**
  - **Clean Architecture en capas horizontales (Api, Application, Domain, Infrastructure):** un cambio toca cuatro proyectos, y para dos casos de uso es mucha ceremonia (interfaces de repositorio, mappers).
  - **Hexagonal completa (puertos y adaptadores en todo):** aísla el dominio de la infraestructura, pero aquí el riesgo principal está en la concurrencia, que vive en SQL (`ON CONFLICT`, `FOR UPDATE`, `UPDATE` condicional, D-27). Ponerle un puerto a la base escondería justo lo que hay que revisar, y se probaría contra simulaciones en vez de PostgreSQL real.
  - **DDD táctico completo (agregados, repositorios, eventos de dominio):** el dominio tiene reglas de tiempo y de consumo, no un ciclo de vida rico de entidades. Un agregado "Asesora" con sus lotes cargaría toda la historia en memoria, que es justo el problema del incidente (D-43).
  - **Vertical slices:** todo lo de un caso de uso vive en una carpeta: endpoint, validación, acceso a datos y respuesta.
- **Decisión:** slices `ConsultarSaldo/` (en Puntos) y `Redimir/` (en Redenciones). Las reglas de negocio puras viven en `Puntos/Dominio/`, sin HTTP ni EF, y las reutilizan el slice de redención y la semilla.
- **Por qué:** el cambio de C-18 (máximo de unidades por asesora) toca un solo slice (`Redimir`) más su tabla, lo que hace la guía de extensión corta y localizada.
- **No es "slices en vez de DDD y hexagonal": tomo de cada uno lo que paga en este contexto:**
  - **De DDD, la parte estratégica:** los módulos Puntos y Redenciones son contextos delimitados, y el código usa el lenguaje del negocio (lote, consumo, campaña vigente, asesora activa). La parte táctica solo donde está la complejidad: reglas puras e inmutables (`Campana`, `Calendario`, `PlanificadorConsumo`, `ReglaActividad`, D-19), probadas sin base de datos.
  - **De hexagonal, puertos solo en las fronteras reales:** `TimeProvider` (el reloj, D-15), `IRedencionesRecientes` (entre módulos, D-25) e `IPuntoDeFalla` (para probar la atomicidad). La base no lleva puerto, a propósito (D-40).
  - **Regla de dependencias:** que Puntos no conozca a Redenciones lo imponen las referencias entre proyectos: no compilaría. Que `Dominio/` no use HTTP ni EF es una convención del módulo, que hoy se cumple. Si el equipo crece, la volvería obligatoria con una prueba de arquitectura (por ejemplo NetArchTest) o con un proyecto `Lumina.Puntos.Dominio` sin esas dependencias.
- **Cuándo lo cambiaría:** si el dominio creciera en ciclo de vida (por ejemplo, redenciones que se aprueban, se despachan y se devuelven), introduciría agregados con invariantes propias dentro del módulo afectado, sin reorganizar los demás.
- **Consecuencias y trade-offs:** puede haber algo de duplicación entre slices. Lo acepto frente a abstracciones prematuras. Lo que sí se comparte (reglas de dominio) está en un único lugar.
- **Dónde se ve:** `src/Modulos/Lumina.Puntos/PuntosModulo.cs` y `src/Modulos/Lumina.Redenciones/RedencionesModulo.cs` (comentarios con la estructura).

### D-05 Un proyecto por módulo y un contrato `IModulo`
- **Tema:** arquitectura
- **Contexto:** las fronteras entre módulos deben ser reales, no solo carpetas.
- **Alternativas consideradas:**
  - **Un solo proyecto con carpetas por módulo:** es más rápido de montar, pero nada impide que un módulo use clases internas de otro.
  - **Un proyecto por módulo:** el compilador hace cumplir las fronteras (`internal` y referencias explícitas).
- **Decisión:** proyectos `Lumina.Puntos` y `Lumina.Redenciones`, más el núcleo `Lumina.Compartido` y el host `Lumina.Api`. Cada módulo implementa `IModulo` (servicios, endpoints y ensamblado de configuraciones EF), y el host los registra en una línea cada uno.
- **Por qué:** una dependencia indebida entre módulos falla al compilar, no en revisión de código.
- **Consecuencias y trade-offs:** hay más archivos `.csproj` y las referencias tienen que mantenerse.
- **Dónde se ve:** `Lumina.slnx`, `src/Lumina.Api/Program.cs`.

### D-06 Un único DbContext para todo el monolito
- **Tema:** datos
- **Contexto:** la redención modifica en una transacción tablas de los dos módulos: asesora y lotes (Puntos), existencias, redención, consumos e idempotencia (Redenciones).
- **Alternativas consideradas:**
  - **Un DbContext por módulo:** es el aislamiento "de libro", pero obliga a compartir a mano la conexión y la transacción (`UseTransaction`) y a llevar dos historiales de migraciones.
  - **Un DbContext compartido:** cada módulo aporta sus `IEntityTypeConfiguration` y el contexto las descubre por `IModulo`.
- **Decisión:** `LuminaDbContext` en el núcleo compartido. No referencia a ningún módulo; recibe los ensamblados por inyección.
- **Por qué:** la transacción de la redención es una sola y local (D-03). Un solo contexto la hace trivial y menos propensa a errores.
- **Consecuencias y trade-offs:** las fronteras de datos se respetan por convención (cada módulo configura solo sus tablas), no por el contexto. Las migraciones viven en el host, que es el único que ve el modelo completo.
- **Dónde se ve:** `src/Lumina.Compartido/Datos/LuminaDbContext.cs`, `src/Lumina.Api/Infraestructura/Persistencia.cs`.

### D-07 Acceso a datos: EF Core, con SQL explícito en los pasos de concurrencia
- **Tema:** datos
- **Contexto:** hay que mapear siete tablas y manejar migraciones, y los pasos críticos (idempotencia, bloqueo de la asesora y existencias condicionales) tienen que ser visibles y auditables.
- **Alternativas consideradas:**
  - **Dapper con SQL:** es muy explícito, pero el mapeo y las migraciones se mantienen a mano.
  - **Solo EF Core con LINQ:** no expresa `FOR UPDATE` ni `ON CONFLICT`, y el bloqueo quedaría implícito.
- **Decisión:** EF Core 10 con Npgsql y nombres snake_case (`EFCore.NamingConventions`). `FromSql … FOR UPDATE`, `INSERT … ON CONFLICT` y `ExecuteUpdateAsync` condicional se usan en los tres pasos críticos.
- **Por qué:** se gana productividad (mapeo, migraciones y proyecciones `AsNoTracking`) sin esconder el SQL que garantiza la consistencia.
- **Consecuencias y trade-offs:** hay que conocer qué SQL genera EF. En Development se registra cada comando para revisarlo.
- **Dónde se ve:** `src/Lumina.Api/Infraestructura/Persistencia.cs`, `appsettings.Development.json`.

### D-08 Sin estrategia de reintentos de Npgsql (`EnableRetryOnFailure`)
- **Tema:** datos
- **Contexto:** el POST abre su propia transacción.
- **Alternativas consideradas:**
  - **Activar reintentos:** da resiliencia ante caídas transitorias, pero es incompatible con transacciones abiertas por el usuario si no se envuelven, y un reintento a mitad de una redención es peligroso.
  - **No activarlos:** el cliente reintenta con la misma `Idempotency-Key`, que es el mecanismo diseñado para eso.
- **Decisión:** no activarla.
- **Por qué:** la idempotencia ya cubre el reintento de forma segura y explícita.
- **Consecuencias y trade-offs:** un fallo transitorio devuelve 5xx y la tableta reintenta.
- **Dónde se ve:** `src/Lumina.Api/Infraestructura/Persistencia.cs`.

### D-09 Migraciones EF aplicadas al arrancar
- **Tema:** operación
- **Contexto:** `docker compose up` debe dejar el sistema listo, y C-18 agregará una tabla o columna.
- **Alternativas consideradas:**
  - **`EnsureCreated`:** es simple, pero no deja historial de esquema y no permite evolucionar.
  - **Scripts SQL manuales:** dan control total, pero son un paso más que alguien puede olvidar.
  - **`MigrateAsync` al arrancar:** usa el historial versionado de EF, y en EF 10 toma un candado de migración, así que es seguro aunque arranquen varias instancias.
- **Decisión:** `Database.MigrateAsync()` al arrancar; después irá la semilla si la base está vacía.
- **Por qué:** sirve en local y en pruebas con un solo comando, y el historial de migraciones es justo lo que necesita la guía de extensión.
- **Consecuencias y trade-offs:** en producción real se preferiría un paso de despliegue separado (bundle de migraciones). Queda en "Si tuviera más tiempo".
- **Dónde se ve:** `src/Lumina.Api/Infraestructura/Persistencia.cs` (`MigrarBaseDeDatosAsync`).

### D-10 Versiones centralizadas y fijadas, y solo nuget.org
- **Tema:** operación
- **Contexto:** NuGet ya publica la línea 11.x (.NET 11), que no compila sobre net10. La máquina además tiene un feed privado configurado.
- **Alternativas consideradas:**
  - **Versión por `.csproj` y "última estable":** con eso, un `dotnet add package` traería la 11.x y rompería la compilación.
  - **Central Package Management (`Directory.Packages.props`) con 10.x fijas y un `nuget.config` propio:** da un solo lugar para las versiones y orígenes explícitos.
- **Decisión:** Central Package Management con versiones 10.x fijadas, más `nuget.config` con solo nuget.org y mapeo de orígenes.
- **Por qué:** la compilación es reproducible en cualquier máquina y en Docker, y se evita la confusión de dependencias entre feeds (riesgo de cadena de suministro).
- **Consecuencias y trade-offs:** subir de versión es un cambio explícito en un solo archivo.
- **Dónde se ve:** `Directory.Packages.props`, `nuget.config`, `Directory.Build.props`.

### D-11 Docker Compose: `db` con volumen nombrado y `api` con imagen multi-stage
- **Tema:** operación
- **Contexto:** debe ejecutarse localmente sin despliegue en la nube y los datos deben sobrevivir a reinicios.
- **Alternativas consideradas:**
  - **Solo la base en Docker y la API con `dotnet run`:** es más rápido para depurar, pero no prueba la imagen.
  - **Las dos en compose:** el sistema completo se levanta con un comando, y la API sigue pudiendo ejecutarse local contra la `db` del compose.
- **Decisión:** las dos en compose:
  - `db`: `postgres:17-alpine`, con el volumen `pgdata`, healthcheck con `pg_isready` y `api` esperando a que esté saludable.
  - `api`: Dockerfile multi-stage (SDK solo en la etapa de compilación), restauración en una capa propia para aprovechar la caché, y usuario sin privilegios (`$APP_UID`).
- **Por qué:** `docker compose up` deja todo funcionando. El desarrollo diario sigue con `docker compose up -d db` + `dotnet run`.
- **Consecuencias y trade-offs:** el puerto 5432 del host queda ocupado por la base. `docker compose down -v` borra los datos a propósito.
- **Dónde se ve:** `docker-compose.yml`, `src/Lumina.Api/Dockerfile`, `.dockerignore`.

### D-12 Cadena de conexión fuera de la configuración base
- **Tema:** seguridad
- **Contexto:** no se deben versionar credenciales de entornos reales.
- **Alternativas consideradas:**
  - **En `appsettings.json`:** viajaría a todos los entornos.
  - **En `appsettings.Development.json` (credencial local de desarrollo) y por variable de entorno `ConnectionStrings__Lumina` en los demás entornos.**
- **Decisión:** la segunda. Si falta la cadena, la API falla al arrancar con un mensaje que dice qué variable configurar.
- **Por qué:** la credencial versionada solo abre un contenedor local. En otro entorno vendría de un gestor de secretos.
- **Consecuencias y trade-offs:** la contraseña de desarrollo (`lumina_dev`) es pública a propósito y se puede sobrescribir con `POSTGRES_PASSWORD`.
- **Dónde se ve:** `src/Lumina.Api/appsettings*.json`, `docker-compose.yml`.

### D-13 OpenAPI nativo de ASP.NET con Swagger UI, solo en Development
- **Tema:** stack
- **Contexto:** se necesita explorar y probar la API a mano.
- **Alternativas consideradas:**
  - **Swashbuckle completo (generador + UI):** el generador es de terceros y duplica lo que ya trae .NET 10.
  - **Scalar:** buena interfaz, pero es una dependencia más y el equipo conoce Swagger.
  - **`Microsoft.AspNetCore.OpenApi` (nativo, OpenAPI 3.1) + `Swashbuckle.AspNetCore.SwaggerUI`:** documento oficial y la interfaz conocida.
- **Decisión:** la tercera, expuesta solo en Development (`/swagger`, `/openapi/v1.json`).
- **Por qué:** el generador es el soportado por Microsoft y la UI es solo estática.
- **Consecuencias y trade-offs:** en producción no se expone la superficie de la API (menor exposición).
- **Dónde se ve:** `src/Lumina.Api/Program.cs`.

### D-14 Endpoint operativo `/health`
- **Tema:** operación
- **Contexto:** el enunciado dice "solo existen estos dos endpoints".
- **Alternativas consideradas:**
  - **No exponer nada:** no se puede verificar desde fuera que la API ve la base.
  - **`/health` con un chequeo del DbContext:** no expone datos de negocio.
- **Decisión:** se expone `/health`. Lo interpreto como infraestructura, no como un tercer endpoint de negocio, y no aparece en el contrato OpenAPI.
- **Por qué:** permite que compose, el monitoreo y las pruebas de humo verifiquen la conexión. Habría ayudado a diagnosticar el incidente del 16 de noviembre.
- **Consecuencias y trade-offs:** si el evaluador lo considera fuera de alcance, eliminarlo es una línea.
- **Dónde se ve:** `src/Lumina.Api/Program.cs`, `tests/Lumina.Api.Tests/ArranqueTests.cs`.

### D-15 Reloj inyectable (`TimeProvider`) y hora de Colombia con desfase fijo
- **Tema:** diseño
- **Contexto:** tránsito, vencimiento, actividad e idempotencia dependen de "ahora", y las pruebas deben reproducir el 19 de noviembre a las 08:10.
- **Alternativas consideradas:**
  - **`DateTime.Now` o `now()` de la base:** las pruebas no son deterministas.
  - **Una interfaz de reloj propia:** funciona, pero reinventa lo que ya trae .NET 8+.
  - **`TimeProvider` + `FakeTimeProvider`:** es estándar.
- **Decisión:** `TimeProvider` registrado como singleton. Ninguna regla usa `now()` de PostgreSQL. `HoraColombia` aplica un desfase fijo de -05:00.
- **Por qué:** Colombia no tiene horario de verano, así que no hace falta una base de zonas horarias. En la base todo va en UTC (`timestamptz`) y en el contrato se expone con -05:00.
- **Consecuencias y trade-offs:**
  - Si la empresa operara en otro país, habría que usar zonas IANA.
  - **Reloj de demostración:** los datos de 4.1 son del 19 de noviembre (C-17); con el reloj real, el catálogo vigente es otro y la tableta no podría redimir. En **Development**, `Reloj:Inicio` hace que la API arranque en esa fecha y avance en tiempo real. Fuera de Development se ignora y siempre se usa el reloj del sistema.
- **Dónde se ve:** `src/Lumina.Compartido/Tiempo/HoraColombia.cs`, `src/Lumina.Api/Infraestructura/RelojDeDemostracion.cs`, `tests/Lumina.Puntos.Tests/HoraColombiaTests.cs`.

### D-16 JSON en snake_case global
- **Tema:** diseño
- **Contexto:** el contrato 4.2 usa `disponible_desde`, `saldo_disponible` y `calculado_en`.
- **Alternativas consideradas:** `[JsonPropertyName]` en cada propiedad (repetitivo y fácil de olvidar), o una política global `SnakeCaseLower`.
- **Decisión:** la política global.
- **Por qué:** el contrato se cumple por defecto, también en los campos que agregue C-18.
- **Consecuencias y trade-offs:** ninguna relevante.
- **Dónde se ve:** `src/Lumina.Api/Program.cs`.

### D-17 Pruebas: xUnit + WebApplicationFactory + Testcontainers
- **Tema:** pruebas
- **Contexto:** hay que probar concurrencia, idempotencia y transacciones reales con un solo comando.
- **Alternativas consideradas:**
  - **EF InMemory o SQLite en memoria:** no tienen `FOR UPDATE` ni transacciones reales, así que las pruebas de carrera serían falsas.
  - **Usar la `db` del compose:** depende de que el desarrollador la haya levantado y comparte el volumen con los datos de desarrollo.
  - **Testcontainers:** levanta un PostgreSQL efímero por ejecución, idéntico al real, y lo destruye al terminar.
- **Decisión:** Testcontainers con un contenedor compartido por colección, y la API real en memoria con `WebApplicationFactory`. Las pruebas unitarias del dominio van en un proyecto aparte que no necesita Docker.
- **Por qué:** `dotnet test` es el único comando y las pruebas ejercitan el SQL real.
- **Consecuencias y trade-offs:** las pruebas de integración necesitan Docker en marcha (sobre 2 s de arranque del contenedor).
- **Dónde se ve:** `tests/Lumina.Api.Tests/Infraestructura/`, `tests/Lumina.Puntos.Tests/`.

### D-18 Avisos de nulabilidad como errores de compilación
- **Tema:** pruebas
- **Contexto:** un `null` inesperado en saldo o consumos es un error de negocio silencioso.
- **Alternativas consideradas:** dejarlos como avisos (se ignoran con facilidad), `TreatWarningsAsErrors` global (frena por avisos menores) o solo `Nullable` como error.
- **Decisión:** `WarningsAsErrors=Nullable` en `Directory.Build.props`.
- **Por qué:** es el compromiso entre rigor y velocidad en una prueba de 120 minutos.
- **Consecuencias y trade-offs:** hay que declarar la nulabilidad de forma explícita en entidades y DTO.
- **Dónde se ve:** `Directory.Build.props`.

### D-19 Núcleo funcional: reglas puras sobre registros inmutables, separadas de las entidades de EF
- **Tema:** patrón
- **Contexto:** las reglas de negocio (vencimiento, tránsito, consumo, actividad) se usan en el GET, en el POST y en la semilla, y deben probarse sin base de datos.
- **Alternativas consideradas:**
  - **DDD con agregados ricos** (`Lote.Consumir()` que muta el estado): encapsula, pero la consistencia real ante 40 tabletas no la dan los objetos en memoria, la dan la transacción y los `UPDATE` condicionales. Además mezcla las reglas con el seguimiento de cambios de EF.
  - **Lógica dentro del handler:** es rápido, pero queda duplicada entre el GET, el POST y la semilla, y no se prueba sin Docker.
  - **Funciones puras sobre `record` inmutables** (núcleo funcional, capa imperativa alrededor).
- **Decisión:** la tercera. `LotePuntos` es una foto inmutable. `CalculoSaldo`, `PlanificadorConsumo`, `ReglasLote` y `ReglaActividad` no tocan la base. El slice proyecta la entidad a la foto y aplica el plan con SQL.
- **Por qué:** 34 pruebas unitarias en ~100 ms sin Docker, una sola fuente para las reglas, y la concurrencia queda donde se garantiza: en la base.
- **Consecuencias y trade-offs:** hay que proyectar de entidad a registro (`LoteEntidad.ADominio()`). Las entidades de EF son anémicas a propósito.
- **Dónde se ve:** `src/Modulos/Lumina.Puntos/Dominio/`, `tests/Lumina.Puntos.Tests/Dominio/`.

### D-20 Tiempo como intervalos semiabiertos: el lote vale hasta el lunes 00:00:00, sin incluirlo
- **Tema:** diseño
- **Contexto:** el calendario dice "cierre domingo 23:59", y PostgreSQL guarda microsegundos.
- **Alternativas consideradas:**
  - **Guardar "23:59:59.9999999" y comparar con `>`:** Postgres puede redondear a la medianoche siguiente y cambiar el resultado del borde.
  - **Comparar por fecha (día):** pierde la hora, y el tránsito de 48 h necesita hora exacta.
  - **Intervalo [inicio, fin exclusivo):** el cierre se muestra como 23:59:59 y la regla compara con el lunes 00:00:00.
- **Decisión:** la tercera (`Campana.FinExclusivo`, `ReglasLote.Estado`). Además, el calendario se valida al crearse (orden consecutivo, sin huecos, inicio en lunes).
- **Por qué:** sin huecos ni solapes entre campañas y sin sorpresas de precisión. Los bordes de S-01 y S-02 tienen pruebas.
- **Consecuencias y trade-offs:** en el código hay dos conceptos, el cierre que se muestra y el fin exclusivo.
- **Dónde se ve:** `src/Modulos/Lumina.Puntos/Dominio/Campana.cs`, `ReglasLote.cs`.

### D-21 Sin MediatR ni CQRS formal en los slices
- **Tema:** patrón
- **Contexto:** los vertical slices suelen ir de la mano con MediatR.
- **Alternativas consideradas:**
  - **MediatR:** desacopla el endpoint del handler y facilita comportamientos transversales, pero desde 2025 tiene licencia comercial y para dos handlers es una indirección que no paga.
  - **CQRS con buses y modelos separados:** el GET y el POST ya están separados por slice.
  - **El endpoint llama directo a su handler.**
- **Decisión:** el endpoint de Minimal API llama a su handler. Lo transversal (autenticación, validación) va en filtros y en el pipeline de ASP.NET.
- **Por qué:** se rastrea con "ir a definición" y no hay dependencia con licencia.
- **Consecuencias y trade-offs:** si crecieran los comportamientos transversales, se reevaluaría.
- **Dónde se ve:** `src/Modulos/*/` (slices).

### D-22 Las invariantes críticas también en la base: CHECK, FK entre módulos y triggers
- **Tema:** datos
- **Contexto:** ni un error de código puede dejar existencias negativas, lotes en negativo o redenciones modificadas.
- **Alternativas consideradas:**
  - **Solo validación en código:** un bug o un script manual lo rompe.
  - **Restricciones en la base:** `CHECK` (existencias ≥ 0, 0 ≤ restante ≤ puntos), `FK` (consumo → lote, redención → asesora, aunque crucen módulos) y triggers PL/pgSQL que impiden `UPDATE`/`DELETE` en `redencion` y `consumo`.
- **Decisión:** la segunda, como segunda línea de defensa, además de la validación en el dominio.
- **Por qué:** la sección 6 exige que no haya doble gasto y el glosario dice que "una redención registrada no se anula ni se modifica". La base lo garantiza aunque falle el código.
- **Consecuencias y trade-offs:** las FK entre módulos acoplan sus esquemas. Lo acepto porque es un solo despliegue (D-03). Una corrección legítima de una redención tendría que ser un movimiento compensatorio, nunca un `UPDATE`.
- **Dónde se ve:** `src/Modulos/*/Datos/Configuraciones.cs`, migración `Inicial`, `tests/Lumina.Api.Tests/Datos/DefensasDeBaseTests.cs`.

### D-23 Pruebas aisladas con base plantilla clonada (`CREATE DATABASE … TEMPLATE`)
- **Tema:** pruebas
- **Contexto:** cada prueba de integración necesita los datos de 4.1 intactos, y migrar y sembrar en cada prueba es lento.
- **Alternativas consideradas:**
  - **Transacción revertida por prueba:** no sirve para probar transacciones ni concurrencia, porque la prueba misma abre transacciones.
  - **Truncar y volver a sembrar:** es lento y frágil con FK y triggers.
  - **Respawn:** es una dependencia más.
  - **Plantilla clonada:** milisegundos por base.
- **Decisión:** el fixture crea `semilla` una vez (migración + datos de 4.1) y cada prueba clona su propia base.
- **Por qué:** aislamiento total sin pagar migración y semilla en cada prueba. 13 pruebas de integración en ~2 s.
- **Consecuencias y trade-offs:** las bases clonadas se acumulan hasta que el contenedor se destruye al final, lo cual es aceptable.
- **Dónde se ve:** `tests/Lumina.Api.Tests/Infraestructura/PostgresFixture.cs`.

### D-24 Semilla en el host, con las reglas del dominio y pruebas con valores literales
- **Tema:** datos
- **Contexto:** los datos de 4.1 cruzan los dos módulos, y las redenciones históricas no dicen de qué lotes salieron.
- **Alternativas consideradas:**
  - **Semilla por módulo:** se fragmentaría el orden de carga (las redenciones necesitan lotes y asesoras).
  - **SQL estático con consumos calculados a mano:** se desincroniza de las reglas.
  - **Semilla en el host usando el dominio.**
- **Decisión:** `Semilla.CargarSiVaciaAsync` en el host. Es idempotente, transaccional y usa `ReglasLote` y `PlanificadorConsumo` (S-05).
- **Por qué:** una sola fuente de reglas. Para que la semilla no se valide a sí misma, las pruebas verifican valores literales (L-1 = 200, RD-000001/000002, 7.470 puntos).
- **Consecuencias y trade-offs:** la semilla corre al arrancar si la base está vacía. En producción real los datos vendrían de los sistemas de facturación.
- **Dónde se ve:** `src/Lumina.Api/Infraestructura/Semilla.cs`, `tests/Lumina.Api.Tests/Datos/DatosInicialesTests.cs`.

### D-25 Puerto `IRedencionesRecientes`: inversión de dependencias entre módulos
- **Tema:** arquitectura
- **Contexto:** el GET (módulo Puntos) devuelve `redenciones_recientes`, que son del módulo Redenciones, y Redenciones ya depende de Puntos (reglas de consumo). Una referencia directa crearía un ciclo.
- **Alternativas consideradas:**
  - **Mover el slice del GET a Redenciones:** el saldo es de Puntos, así que quedaría en el módulo equivocado.
  - **SQL directo de Puntos sobre la tabla `redencion`:** rompe la frontera, porque Puntos conocería el esquema de otro módulo.
  - **Un evento o una proyección:** es excesivo para una lectura síncrona.
  - **Un puerto definido por el consumidor:** Puntos declara `IRedencionesRecientes` y Redenciones lo implementa y lo registra.
- **Decisión:** el puerto. El contrato `RedencionContrato` vive en el núcleo compartido porque lo emiten dos endpoints.
- **Por qué:** las dependencias van en una sola dirección (Redenciones → Puntos) y el compilador impide el ciclo.
- **Consecuencias y trade-offs:** una interfaz más. El host debe registrar los dos módulos (ya lo hace `ModulosRegistrados`).
- **Dónde se ve:** `src/Modulos/Lumina.Puntos/ConsultarSaldo/IRedencionesRecientes.cs`, `src/Modulos/Lumina.Redenciones/Consultas/RedencionesRecientes.cs`.

### D-26 Validación del POST sobre el JSON crudo (`JsonElement`)
- **Tema:** diseño
- **Contexto:** el contrato exige un 400 `{errores:[{campo, mensaje}]}` que diga qué corregir, también para `"cantidad": "2"` o `1.5`.
- **Alternativas consideradas:**
  - **Enlace de datos a un DTO con DataAnnotations:** `"2"` falla antes de validar y produce un 400 genérico sin el campo.
  - **FluentValidation:** es una dependencia más y no evita ese fallo de enlace.
  - **Leer `JsonElement` y validar tipo y rango por campo.**
- **Decisión:** la tercera, y además reportando todos los errores a la vez. El 400 de catálogo (premio que no está vigente en el centro) se valida contra la base, dentro del flujo.
- **Por qué:** mensajes accionables para una población mayor de 55 años, con las mismas reglas que replicará el cliente (Parte 2).
- **Consecuencias y trade-offs:** el documento OpenAPI declara el cuerpo con `.Accepts<RedimirCuerpo>`, porque no se infiere del parámetro.
- **Dónde se ve:** `src/Modulos/Lumina.Redenciones/Redimir/SolicitudRedencion.cs`.

### D-27 Concurrencia: READ COMMITTED con candados en orden fijo
- **Tema:** rendimiento
- **Contexto:** con 40 tabletas a la vez, no puede haber doble gasto de puntos ni de unidades (sección 6). El POST debe tener p95 ≤ 500 ms.
- **Alternativas consideradas:**
  - **SERIALIZABLE:** es correcto, pero aborta transacciones ante conflictos y obliga a reintentar en el servidor. Los 409 se vuelven difíciles de explicar.
  - **Bloqueo optimista con versión (`xmin`):** genera más conflictos en el pico de 8 a 11, que concentra el 60 % de 9.000 redenciones.
  - **READ COMMITTED con candados explícitos:**
    1. PK de `idempotencia` con `INSERT … ON CONFLICT`: un reenvío simultáneo espera al primero.
    2. `SELECT … FOR UPDATE` sobre la asesora: sus lotes no se gastan dos veces.
    3. `UPDATE … WHERE existencias >= :cant`: PostgreSQL reevalúa la condición después de obtener el candado de la fila.
- **Decisión:** la tercera, con el orden fijo idempotencia → asesora → premio para que no haya deadlocks.
- **Por qué:** cada candado protege exactamente un recurso disputado. Las asesoras distintas no se bloquean entre sí, salvo por el mismo premio.
- **Consecuencias y trade-offs:** un premio muy demandado serializa sus redenciones en esa fila, pero la transacción dura pocos milisegundos. Las pruebas de carrera lo cubren (última unidad, mismos puntos, cinco reenvíos simultáneos).
- **Dónde se ve:** `src/Modulos/Lumina.Redenciones/Redimir/RedimirHandler.cs`, `tests/Lumina.Api.Tests/Redimir/RedimirTests.cs`.

### D-28 El 400 de catálogo va después de la idempotencia
- **Tema:** diseño
- **Contexto:** la primera versión de S-04 ponía todos los 400 antes de la idempotencia.
- **Alternativas consideradas:**
  - **Todo el 400 primero:** si la tableta reenvía una redención confirmada justo después del cierre de campaña (domingo 23:59 → lunes), el premio ya no es "vigente" y recibiría 400 en lugar de la respuesta 201 original. Eso rompe la promesa de idempotencia.
  - **Separar la validación:** forma (tipos y rangos) → idempotencia → catálogo (contra la base).
- **Decisión:** separar.
- **Por qué:** un reenvío con la misma clave siempre devuelve lo que ya pasó, sin importar cambios posteriores del catálogo.
- **Consecuencias y trade-offs:** el supuesto S-04 y la spec se ajustan a este orden.
- **Dónde se ve:** `RedimirHandler.ManejarAsync`, pasos 1 a 3.

### D-29 Respuesta idempotente guardada como `text`, no como `jsonb`
- **Tema:** datos
- **Contexto:** la prueba del reenvío simultáneo falló. PostgreSQL normaliza `jsonb` (reordena claves y cambia espacios), y el reenvío devolvía el mismo contenido con otros bytes y otro orden de campos.
- **Alternativas consideradas:**
  - **`jsonb` y volver a serializar al leer:** agrega complejidad y no garantiza bytes idénticos.
  - **`text` con el cuerpo exacto que se envió.**
- **Decisión:** `text`. La migración `Inicial` se corrigió en su lugar porque nunca se había aplicado en un entorno compartido; si ya estuviera aplicada, habría sido una migración nueva.
- **Por qué:** idempotencia significa la misma respuesta, byte a byte.
- **Consecuencias y trade-offs:** no se puede consultar dentro del JSON con operadores `jsonb`, y no hace falta.
- **Dónde se ve:** `src/Modulos/Lumina.Redenciones/Datos/Configuraciones.cs`.

### D-30 Sesión simulada con JWT HS256, y cómo entraría la identidad corporativa
- **Tema:** seguridad
- **Contexto:** la sección 6 pide una sesión simulada y explicar cómo entraría la identidad corporativa.
- **Alternativas consideradas:**
  - **Cabeceras falsas (`X-Usuario`):** no ejercitan el pipeline real de autenticación.
  - **Un endpoint de login:** el contrato limita la API a dos endpoints.
  - **JWT HS256 validado por `JwtBearer`**, con emisor, audiencia, expiración y algoritmo fijados, y emitido por una herramienta de línea de comandos.
- **Decisión:** JWT HS256 (`sub`, `rol`, `centro`, `exp`) y `tools/EmitirToken`. El rol y el centro salen del token, nunca del cuerpo ni de la URL (S-12).
- **Identidad corporativa:** se cambia la configuración de `JwtBearer` a `Authority` del proveedor OIDC (por ejemplo Entra ID), que valida con la clave pública (RS256). `rol` y `centro` llegarían como claims o app roles del proveedor. Los endpoints y las políticas no cambian.
- **Por qué:** se prueba el pipeline real de autenticación, que es el mismo que usará producción.
- **Consecuencias y trade-offs:** el secreto HS256 es simétrico y debe tener al menos 32 bytes (la API valida esto al arrancar). Con un proveedor real, la API ya no tendría secreto.
- **Dónde se ve:** `src/Lumina.Compartido/Seguridad/SesionSimulada.cs`, `tools/EmitirToken/`.

### D-31 Errores 500 genéricos y dependencia vulnerable fijada
- **Tema:** seguridad
- **Contexto:** un 500 no debe filtrar trazas ni datos (Ley 1581). Además, `JwtBearer` trae de forma transitiva `Microsoft.Bcl.Cryptography` 10.0.2, con una vulnerabilidad alta (GHSA-jhxf-6qff-p2jg).
- **Alternativas consideradas:**
  - **Errores:** la página de excepciones de desarrollo, o `UseExceptionHandler` + `ProblemDetails`.
  - **Vulnerabilidad:** ignorar el aviso, o fijar la transitiva con `CentralPackageTransitivePinningEnabled`.
- **Decisión:** `ProblemDetails` genérico y la transitiva fijada en 10.0.16.
- **Por qué:** la compilación queda sin avisos de seguridad y un 500 no expone nada. Hay una prueba que comprueba que el mensaje interno no sale en la respuesta.
- **Consecuencias y trade-offs:** subir `JwtBearer` en el futuro obliga a revisar la versión fijada.
- **Dónde se ve:** `src/Lumina.Api/Program.cs`, `Directory.Packages.props`.

### D-32 "Ahora" truncado al segundo
- **Tema:** diseño
- **Contexto:** el reloj del sistema tiene precisión de 100 ns, PostgreSQL de microsegundos, y el contrato muestra `2026-11-19T08:14:00-05:00`.
- **Alternativas consideradas:** usar el instante con fracciones (salidas con decimales y diferencias de precisión con la base) o truncarlo al segundo.
- **Decisión:** `HoraColombia.AhoraAlSegundo` en los dos endpoints.
- **Por qué:** el segundo es la precisión del negocio (S-01) y las fechas salen limpias y comparables.
- **Consecuencias y trade-offs:** dos redenciones de la misma asesora en el mismo segundo tienen la misma `fecha_hora`. El orden se desempata por id.
- **Dónde se ve:** `src/Lumina.Compartido/Tiempo/HoraColombia.cs`.

### D-33 El descuento de existencias es el último paso antes del COMMIT (hallazgo de la medición)
- **Tema:** rendimiento
- **Contexto:** la primera medición del POST con 40 tabletas concurrentes sobre el mismo premio dio un p95 de **598 ms** (umbral 500). El `UPDATE` de existencias se hacía en el paso 5 y el candado de esa fila, la más disputada, se mantenía durante el plan, los INSERT y el COMMIT. Las 40 redenciones hacían fila.
- **Alternativas consideradas:**
  - **Subir el umbral o "es el entorno":** no; es un problema de diseño.
  - **Reservas de stock asíncronas o una cola:** complejidad y consistencia eventual que el negocio no pide.
  - **Mover el `UPDATE … WHERE existencias >= :cant` al final**, con una verificación previa sin candado para respetar el orden de errores de S-04.
- **Decisión:** la tercera. Si otra tableta ganó la unidad entre la verificación y el `UPDATE`, este afecta 0 filas → 409 `SIN_EXISTENCIAS` y ROLLBACK de todo. La garantía se mantiene: la prueba de carrera por la última unidad sigue en verde.
- **Por qué:** el candado de la fila caliente pasa de durar toda la transacción a durar solo el `UPDATE` + COMMIT. Resultado: **p95 de 598 a 162 ms** con 40 concurrentes. La medición también calienta el pool de conexiones, como en producción.
- **Consecuencias y trade-offs:** en una carrera perdida se descartan los cálculos de la transacción (barato). Regla general que queda: **el recurso más disputado se bloquea al final y por el menor tiempo posible.**
- **Dónde se ve:** `RedimirHandler.cs` (pasos 5 y 9), `tests/Lumina.Api.Tests/Rendimiento/RendimientoTests.cs`.

### D-34 Medición de rendimiento como prueba automática dentro del proceso
- **Tema:** pruebas
- **Contexto:** la sección 7 pide medir el endpoint más exigido. El tiempo de la prueba es limitado.
- **Alternativas consideradas:**
  - **k6 contra la API en compose:** incluye la red real, pero es otra herramienta y otra semilla que mantener.
  - **Una prueba xUnit** con `TestServer` y PostgreSQL real, que falla si se supera el umbral.
- **Decisión:** la prueba xUnit (`Categoria=Rendimiento`). El GET se mide con una asesora con 3.000 filas de historia (120 lotes, 1.440 redenciones y 1.440 consumos): p95 ≈ 8 ms. El POST se mide con 40 concurrentes sobre el mismo premio, el peor caso: p95 ≈ 162 ms.
- **Por qué:** corre con el mismo `dotnet test` y, como prueba de regresión, detecta si alguien vuelve a recorrer la historia.
- **Consecuencias y trade-offs:** no mide la red ni el gateway. k6 contra compose queda en "Si tuviera más tiempo".
- **Dónde se ve:** `tests/Lumina.Api.Tests/Rendimiento/RendimientoTests.cs`.

### D-35 Cliente: React + Vite + TypeScript, sin librerías de estado ni de datos
- **Tema:** stack
- **Contexto:** una sola pantalla con dos vistas (asesora y auxiliar), en Chrome Android, Edge y Firefox, con WCAG 2.2 AA.
- **Alternativas consideradas:** Angular (más estructura de la que pide una pantalla); React con TanStack Query y Redux (caché y estado global que **no queremos** en una tableta compartida); React con `fetch` y estado local.
- **Decisión:** React 19 con estado local y `fetch` nativo con tiempo límite (10 s) y `cache: "no-store"`. Vite con proxy a la API en desarrollo, para usar el mismo origen y no abrir CORS.
- **Por qué:** menos superficie. Una librería de caché de datos guardaría justo lo que la Ley 1581 y la política de la tableta piden no guardar.
- **Consecuencias y trade-offs:** el manejo de reintentos es manual (y explícito, ver D-37).
- **Dónde se ve:** `web/`.

### D-36 Datos de la asesora solo en memoria; la sesión se cierra a los 60 s con aviso previo
- **Tema:** seguridad
- **Contexto:** la v1 guardaba la sesión en localStorage. La política exige que al cerrar no quede nada (memoria, almacenamiento, caché, historial). El 27 % se quejó de que "la pantalla se cerró mientras elegía".
- **Alternativas consideradas:** `sessionStorage` (sobrevive a recargas, pero deja datos), cookie de sesión (persiste en el navegador), solo estado de React.
- **Decisión:**
  - El token y los datos viven solo en el estado de React. Al expirar se descartan y se usa `history.replaceState`.
  - La API responde `no-store` y la página tiene la metaetiqueta equivalente.
  - Aviso accesible (`role="alertdialog"`) 20 s antes del cierre: cualquier toque reinicia el contador (WCAG 2.2.1).
- **Por qué:** se cumple la política sin perder la sesión de quien sigue leyendo el catálogo.
- **Consecuencias y trade-offs:** recargar la página exige volver a ingresar. Es aceptable, y es lo que pide la política.
- **Dónde se ve:** `web/src/App.tsx`, `web/src/useInactividad.ts`, prueba "tras 60 s sin actividad…".

### D-37 En el cliente, la clave de idempotencia es por intento y un envío incierto bloquea el formulario
- **Tema:** diseño
- **Contexto:** "Si el envío falla, no queda una redención doble". El 18 % dijo "no supe si el premio quedó registrado".
- **Alternativas consideradas:** una clave nueva por clic (un reintento duplica); reintento automático en segundo plano (la asesora no entiende qué pasa); una clave por intento con reintento explícito.
- **Decisión:** `crypto.randomUUID()` al enviar. Si la respuesta es incierta (red o 5xx), el formulario se bloquea y solo queda "Reintentar" con **la misma clave**. Una redención nueva lleva una clave nueva.
- **Por qué:** es imposible duplicar por error, y la asesora ve con claridad "no se registrará dos veces".
- **Consecuencias y trade-offs:** si se cierra la sesión con un envío incierto, al volver a entrar el resultado se ve en "redenciones recientes".
- **Dónde se ve:** `web/src/componentes/FormRedencion.tsx`, pruebas de reintento con la misma clave.

### D-38 El error de saldo nunca se muestra como "0 puntos"
- **Tema:** diseño
- **Contexto:** es el agravante del incidente del 16 de noviembre (INCIDENTE.md): la v1 mostraba 0 puntos y deshabilitaba Redimir cuando el saldo fallaba, y las asesoras creyeron que les habían borrado los puntos.
- **Alternativas consideradas:**
  - Mostrar 0 o un guion: es lo que causó los reclamos, porque se confunde con un saldo real.
  - Mostrar el último saldo conocido: obliga a guardarlo en la tableta compartida (va contra la Ley 1581 y la sección 6) y puede estar desactualizado.
  - Un mensaje explícito de error con reintento.
- **Decisión:** cualquier falla del GET muestra "No pudimos consultar el saldo… Tus puntos están a salvo" con un botón Reintentar. Nunca se muestra un número que no venga del servidor.
- **Por qué:** el 18 % dijo "no supe si el premio quedó registrado". La pantalla debe distinguir "no sé" de "tienes 0"; si no lo hace, soporte recibe reclamos por puntos borrados que nunca se borraron.
- **Consecuencias y trade-offs:** si la API cae, la asesora no puede redimir hasta que vuelva, pero sabe que sus puntos siguen ahí y qué hacer (reintentar o pedir ayuda al auxiliar).
- **Dónde se ve:** `web/src/componentes/ConsultaSaldo.tsx`, prueba "NUNCA muestra 0 puntos".

### D-39 Catálogo como configuración de la tableta y `/dev/sesion` solo en Development
- **Tema:** otro
- **Contexto:** el contrato tiene dos endpoints y no incluye catálogo ni login, pero la pantalla necesita la lista de premios y una sesión.
- **Alternativas consideradas:** agregar endpoints (va contra el enunciado); pegar un token a mano (inviable en una tableta); configuración y un endpoint solo de desarrollo.
- **Decisión:**
  - El catálogo de C-17 de CS-PEI es configuración del cliente. El servidor sigue validando premio y existencias.
  - `POST /dev/sesion` existe **solo** en Development y está fuera de OpenAPI, igual que Swagger.
- **Por qué:** se respeta el contrato y la demostración funciona de punta a punta.
- **Consecuencias y trade-offs:** cambiar el catálogo exige desplegar el cliente. Lo correcto a futuro es un endpoint de catálogo, que queda en "Si tuviera más tiempo".
- **Dónde se ve:** `web/src/catalogo.ts`, `src/Lumina.Api/Infraestructura/SesionDesarrollo.cs`.

### D-40 Sin patrón Repository: los slices usan el `DbContext` directamente
- **Tema:** arquitectura
- **Contexto:** hay que decidir si se agrega una capa `IXxxRepository` sobre EF Core.
- **Alternativas consideradas:** Repository genérico (`IRepository<T>`); un Repository por agregado; el `DbContext` directo en cada slice.
- **Decisión:** el `DbContext` directo en cada slice, con consultas compartidas solo donde se repiten (`ConsultasPuntos.CargarCalendarioAsync`).
- **Por qué:**
  - El `DbContext` ya es una unidad de trabajo y cada `DbSet` ya es un repositorio. Una capa encima duplica esa abstracción.
  - La parte crítica de la redención es SQL explícito: `INSERT … ON CONFLICT`, `SELECT … FOR UPDATE` y el `UPDATE` condicional, en un orden fijo de candados. Un Repository escondería justo lo que hay que revisar, o terminaría con métodos a la medida de un solo caso.
  - Con vertical slices, cada slice es dueño de su acceso a datos; no hay otro consumidor que reutilice esos métodos.
  - Las pruebas corren contra PostgreSQL real (Testcontainers), así que no hace falta una interfaz para simular la base: un mock no probaría los candados.
- **Consecuencias y trade-offs:**
  - Cambiar de ORM tocaría cada slice. Es poco probable, y el cambio quedaría contenido por módulo.
  - Si un mismo acceso a datos se repite en varios slices, se extrae a una consulta del módulo, como `ConsultasPuntos`, no a un Repository genérico.
- **Dónde se ve:** `src/Modulos/Lumina.Redenciones/Redimir/RedimirHandler.cs`, `src/Modulos/Lumina.Puntos/ConsultarSaldo/ConsultarSaldoEndpoint.cs`.

### D-41 Proceso: los escenarios del enunciado viven como pruebas ejecutables, no en un framework de specs
- **Tema:** proceso
- **Contexto:** hay 120 minutos para tres partes. Hace falta fijar qué se construye antes de escribir código, y poder revisar lo que genera la IA contra algo verificable.
- **Alternativas consideradas:**
  - OpenSpec completo (proposal, design, specs y tasks). Lo empecé para el corte 1 (commit `c493e0e`).
  - Codificar directo y documentar al final.
  - Escenarios como pruebas ejecutables, más DECISIONES.md para supuestos y decisiones.
- **Decisión:**
  - Escenarios como pruebas, más DECISIONES.md. Retiré OpenSpec del repositorio; queda en el historial de git.
  - Los escenarios del enunciado son la especificación y están escritos como pruebas: el guion S1 a S7 es `Secuencia19NovTests`, y cada borde tiene una prueba con nombre en español que se lee como un requisito.
  - Los supuestos (S-01 a S-14) y las decisiones van aquí.
  - Uso la IA (Claude Code) como par para escribir código y pruebas. Las decisiones las tomé o las aprobé yo. Las que delegué de forma explícita, como S-14, quedaron registradas aquí para revisarlas y defenderlas.
- **Por qué:**
  - Con OpenSpec, cada hallazgo al implementar (D-28, D-29, D-33, D-34) exigía actualizar proposal, design, specs y tasks además del código. Ese tiempo no cabía en 120 minutos.
  - Una prueba no se desincroniza en silencio: si el comportamiento cambia, falla. Un documento sí puede quedar desactualizado sin que nadie lo note.
- **Consecuencias y trade-offs:**
  - No hay un documento de diseño aparte: el diseño está en estas decisiones y en el código.
  - En un equipo grande, o en un cambio que dure semanas, volvería a usar un flujo de specs como OpenSpec. La extensión de C-18 está especificada en GUIA-EXTENSION.md con sus escenarios de prueba.
- **Dónde se ve:** `tests/`, `web/src/pruebas/`, este archivo y `./probar.sh` (un solo comando para todo).

### D-42 Diseño visual pensado para la tableta del centro
- **Tema:** diseño
- **Contexto:** tableta de 10" compartida, usada de pie y por asesoras mayores de 55 años (22 % dijo que la letra es muy pequeña).
- **Alternativas consideradas:** una librería de componentes (MUI o Chakra); Tailwind; CSS propio con variables.
- **Decisión:** CSS propio con variables y sin dependencias nuevas:
  - el saldo disponible es lo más grande de la pantalla;
  - dos columnas en horizontal y una en vertical;
  - objetivos táctiles de 48 px o más y botones − / + para la cantidad, además del campo;
  - íconos SVG decorativos (`aria-hidden`), porque el texto da el significado;
  - el aviso de inactividad aparece abajo y sin tapar el saldo;
  - las animaciones se apagan con `prefers-reduced-motion`.
- **Por qué:** una librería suma peso y tiempo de aprendizaje para tres pantallas. Con variables, la paleta de marca se cambia en un solo lugar. Los roles, etiquetas y textos no cambiaron, así que las 24 pruebas y la revisión de axe siguen válidas.
- **Consecuencias y trade-offs:** el contraste lo verifiqué a mano (AA o mejor), no con axe en jsdom. Falta probar en una tableta física.
- **Dónde se ve:** `web/src/estilos.css`, `web/src/componentes/Icono.tsx`.

### D-43 Modelo de datos: el saldo sale de lo que queda en cada lote, no de recorrer la historia
- **Tema:** datos
- **Contexto:** la causa raíz del incidente (INCIDENTE.md) es que la v1 recalcula el saldo recorriendo todos los movimientos. El costo crece con la antigüedad de la asesora (unos 476 movimientos por año), y por encima de unos 2.340 movimientos se pasa de los 8 s del gateway.
- **Alternativas consideradas:**
  - Recalcular desde la historia, como la v1: es simple y siempre exacto, pero su costo crece sin límite. Es el incidente.
  - Una tabla de saldo total por asesora: es rápida, pero no sabe qué parte vence ni qué está en tránsito, y no da trazabilidad por lote.
  - Event sourcing con instantáneas: resuelve el costo, pero es demasiada maquinaria para dos endpoints.
  - Guardar `restante` en cada lote y registrar los consumos de cada redención.
- **Decisión:** cada lote guarda sus `puntos` y su `restante`. La redención descuenta `restante` y registra un `consumo` por lote (de qué lote, cuánto y cuándo vence). El GET lee solo los lotes vigentes de la asesora (índice `(asesora, vence)`) y sus 10 redenciones recientes.
- **Por qué:** el costo del GET depende de los lotes vigentes, que son pocos (los puntos vencen en 6 campañas), y no de los años de historia. Se cumple el p95 ≤ 300 ms y la trazabilidad por lote que pide la sección 6.
- **Consecuencias y trade-offs:**
  - `restante` es un dato derivado que puede desviarse de la historia. Lo protegen el `CHECK 0 ≤ restante ≤ puntos`, los consumos inmutables (D-22) y una conciliación nocturna propuesta (R-06).
  - El vencimiento no necesita una tarea que borre puntos: un lote vencido simplemente deja de contar (D-20).
- **Dónde se ve:** `src/Modulos/Lumina.Puntos/Datos/Entidades.cs` (`LoteEntidad`), `ConsultarSaldo/ConsultarSaldoEndpoint.cs`, `Redimir/RedimirHandler.cs` (paso 7). La medición está en `tests/Lumina.Api.Tests/Rendimiento/RendimientoTests.cs`.

## Qué probé, qué no y por qué

| Área | Probado (automático) | No probado y por qué |
|---|---|---|
| Dominio | 34 unitarias: vencimientos, bordes de 48 h y de cierre, FEFO con desempates, actividad | — |
| API | 46 de integración contra PostgreSQL real: guion S1 a S7, 400 (incluidos premio con formato inválido y campos repetidos), 401, 403, 404, idempotencia y 24 h, carreras, falla a mitad de la transacción, inmutabilidad, `no-store` | Carga sostenida durante horas: no hubo tiempo (k6 queda pendiente) |
| Rendimiento | GET con 3.000 movimientos: p95 ≈ 8 ms. POST con 40 concurrentes sobre el mismo premio: p95 ≈ 162 ms | La red y el gateway reales (la medición es dentro del proceso, D-34) |
| Cliente | 24 pruebas: validación igual a la del servidor, idempotencia en el reintento, errores asociados a su campo, error de saldo sin 0, cierre a los 60 s sin dejar datos, vista del auxiliar | Pruebas en dispositivos reales (tableta Android, Edge, Firefox) |
| Accesibilidad | axe sin violaciones en ingreso y en la pantalla de la asesora | Contraste de color: jsdom no calcula estilos, así que la regla está apagada en la prueba (la paleta se eligió con contraste AA). Tampoco se probó con un lector de pantalla real. |

## Lo que dejé fuera y por qué

**La carga real es pequeña, y eso guía todo lo de abajo.**
- 9.000 redenciones por día, el 60 % entre las 8:00 y las 11:00: unas 5.400 en 3 horas, alrededor de **0,5 por segundo**.
- 24 tabletas en total (6 centros × 4).
- Lo medido: GET p95 ≈ 8 ms con 3.000 movimientos y POST p95 ≈ 162 ms con 40 concurrentes sobre el mismo premio (D-34).

Un monolito con un PostgreSQL atiende esto con mucho margen. Todo lo siguiente lo descarté **a propósito**, no por falta de tiempo:

| Lo que no hice | Por qué no aquí | Decisión |
|---|---|---|
| Microservicios | La redención lee y escribe lotes y existencias en una sola transacción; separarlos obliga a sagas justo donde el negocio exige consistencia fuerte. | D-03 |
| MediatR o CQRS formal | Dos casos de uso; sería indirección sin beneficio. | D-21 |
| Patrón Repository | El `DbContext` ya lo es, y ocultaría el SQL de los candados. | D-40 |
| Un DbContext por módulo | La redención necesita una sola transacción. | D-06 |
| Caché (Redis o en el cliente) del saldo | El GET ya mide ≈ 8 ms; una caché podría mostrar un saldo viejo después de redimir y guardaría datos personales (Ley 1581). | D-35 |
| Colas o reservas asíncronas de existencias | Consistencia eventual que el negocio no pide, a 0,5 redenciones por segundo. | D-33 |
| Recalcular el saldo desde la historia de movimientos | Es la causa del incidente. Se guarda lo que queda en cada lote y los consumos para la trazabilidad. | D-43 |
| Librería de componentes de UI | Tres pantallas; CSS propio con variables. | D-42 |
| Endpoints de negocio extra (login, catálogo) | El enunciado limita a dos. Los tokens se emiten con `tools/EmitirToken` o con `/dev/sesion`, que solo existe en Development (D-39). `/health` es operativo, no de negocio (D-14). | D-14, D-39 |
| Modo sin conexión en la tableta | Redimir sin la base rompe la garantía de no gastar dos veces. | D-37 |
| Nube, Kubernetes, identidad real | El enunciado no los espera; la identidad corporativa está explicada en D-30. | D-30 |

## Si tuviera más tiempo (mismo alcance, deuda conocida)
- Aplicar las migraciones como paso de despliegue (EF migration bundle) en vez de al arrancar (D-09).
- Las credenciales desde un gestor de secretos en vez de variables de entorno (D-12).
- k6 contra la API en compose, para medir con la red real y con carga sostenida (D-34).
- Endpoint de catálogo vigente por centro, para no desplegar el cliente cuando cambia el catálogo (D-39).
- Pruebas de punta a punta en navegador (Playwright) en Chrome, Edge y Firefox, y axe con contraste en un navegador real.
- Limpieza diaria de claves de idempotencia vencidas y conciliación nocturna de lotes (RIESGOS R-06, R-11).
- Servicio `web` en docker-compose (hoy el front corre con `npm run dev`).
- Alertas sobre el p95 por endpoint y la tasa de 504, con OpenTelemetry (RIESGOS R-05).

## A mayor escala: qué cambiaría y **cuándo**
No lo construí antes de tiempo. Cada cambio tiene una señal medible que lo justificaría:

| Si pasa esto | Haría esto | Por qué funciona |
|---|---|---|
| Más centros o tabletas, y la CPU de la API sube | Más instancias de la API detrás del balanceador | La API no guarda estado (JWT y nada en memoria), así que escala horizontal sin cambios. |
| Las conexiones a PostgreSQL pasan del ~70 % del máximo | PgBouncer en modo transacción | Cada redención es una transacción corta (D-33). |
| El GET supera los 300 ms de p95 | Primero índices y el plan de la consulta. Luego una réplica de lectura para el auxiliar, pero el GET de la asesora justo después de redimir sigue en la primaria | La asesora debe ver su propio descuento, y una réplica tiene retraso. |
| La espera por candados de `premio_centro` crece (un premio nacional muy disputado) | Repartir las existencias de ese premio en varias filas y descontar de cualquiera con unidades | Reduce la fila caliente sin perder atomicidad (R-02). |
| La tabla `idempotencia` crece sin control | Partición por día y borrar particiones de más de 24 h | Borrar una partición es instantáneo. |
| Se integra el abono de puntos desde facturación | Eventos con *outbox* transaccional hacia el módulo Puntos | El abono no se pierde ni se duplica si el bus falla. |
| Otro equipo necesita desplegar un módulo por su cuenta | Extraer ese módulo a un servicio | Los límites ya existen (`IModulo`, puerto `IRedencionesRecientes`, D-05 y D-25); se cambia una llamada en proceso por una por red. |
| Se activa el máximo por asesora de C-18 | Seguir GUIA-EXTENSION.md | No cambia la arquitectura: una columna, una regla y una consulta dentro del mismo candado. |
