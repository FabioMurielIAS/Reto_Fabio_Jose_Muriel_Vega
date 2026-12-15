# Guía de extensión: máximo de unidades por asesora en la campaña (desde C-18)

**Para quién:** un desarrollador que llega nuevo al proyecto.
**Qué vas a construir:** desde C-18, cada premio puede tener un máximo de unidades que una asesora puede redimir en la campaña. Si una redención lo supera, la API responde `409 MAXIMO_POR_ASESORA` y la tableta lo explica.
**Tiempo estimado:** de medio día a un día, con pruebas.

> Antes de empezar, lee la sección "Estructura" del [README](README.md) y las decisiones D-04 (vertical slices), D-19 (reglas puras), D-27 y D-33 (concurrencia) de [DECISIONES.md](DECISIONES.md). Verifica que `./probar.sh` (o `.\probar.ps1` en Windows) pase en verde antes de tocar nada.

**Mapa de lo que vas a tocar:**

| Capa | Archivo |
|---|---|
| Datos | `src/Modulos/Lumina.Redenciones/Datos/Entidades.cs`, `Datos/Configuraciones.cs` y una migración nueva |
| Regla | `src/Modulos/Lumina.Redenciones/Redimir/ReglaMaximoPorAsesora.cs` (nuevo) |
| Endpoint | `src/Modulos/Lumina.Redenciones/Redimir/RedimirHandler.cs` |
| Pruebas del servidor | `tests/Lumina.Api.Tests/Redimir/` |
| Cliente | `web/src/catalogo.ts`, `web/src/validacion.ts`, `web/src/componentes/FormRedencion.tsx` |
| Pruebas del cliente | `web/src/pruebas/` |

## 0. Decisiones que ya están tomadas (no las cambies sin hablarlo)

| Tema | Decisión | Por qué |
|---|---|---|
| Dónde vive el máximo | Columna `max_por_asesora` (puede ser `NULL`) en `premio_centro`. `NULL` significa sin límite. | El catálogo ya es por campaña y centro, así que el máximo también. Las campañas anteriores a C-18 quedan sin límite sin migrar datos. |
| Qué cuenta como "ya redimido" | La suma de `cantidad` de las redenciones de **esa asesora**, de **ese premio**, con `fecha_hora` dentro de la campaña vigente, **por cualquier canal** (centro o línea telefónica). | El enunciado dice "por asesora en la campaña", sin importar el canal. |
| Orden del error | Después de `ASESORA_INACTIVA` y antes de `SIN_EXISTENCIAS`. | Es un límite de la asesora (como estar activa), no del inventario del centro. |
| Concurrencia | El conteo se hace **dentro de la transacción y después del candado de la asesora** (`FOR UPDATE`). | Dos solicitudes simultáneas de la misma asesora no pueden ver las dos "me queda 1" y llevarse 2. El candado ya existe: solo hay que contar después de él. |

## 1. Datos (módulo Redenciones)

1. En `src/Modulos/Lumina.Redenciones/Datos/Entidades.cs`, agrega a `PremioCentroEntidad`:
   ```csharp
   /// <summary>Máximo de unidades por asesora en la campaña; null = sin límite (campañas anteriores a C-18).</summary>
   public int? MaxPorAsesora { get; init; }
   ```
2. En `Datos/Configuraciones.cs`, dentro de `PremioCentroConfiguracion`, agrega la restricción junto a las demás:
   ```csharp
   t.HasCheckConstraint("ck_premio_centro_max_por_asesora", "max_por_asesora IS NULL OR max_por_asesora > 0");
   ```
3. Crea la migración. **Nunca edites la migración `Inicial`: ya está aplicada.**
   ```bash
   ASPNETCORE_ENVIRONMENT=Development dotnet tool run dotnet-ef migrations add MaximoPorAsesora \
     --project src/Lumina.Api --output-dir Infraestructura/Migraciones
   ```
   Revisa el archivo generado: debe agregar una columna `max_por_asesora integer NULL` y el CHECK, nada más. La API la aplica sola al arrancar.
4. Para la consulta del paso 3 no hace falta un índice nuevo: el índice `(asesora, fecha_hora DESC)` de `redencion` ya la cubre.

## 2. Regla pura (módulo Redenciones, sin base de datos)

Crea `src/Modulos/Lumina.Redenciones/Redimir/ReglaMaximoPorAsesora.cs`:

```csharp
namespace Lumina.Redenciones.Redimir;

public static class ReglaMaximoPorAsesora
{
    /// <summary>Unidades que aún puede redimir; null = sin límite.</summary>
    public static int? Disponibles(int? maximo, int yaRedimidas) =>
        maximo is null ? null : Math.Max(0, maximo.Value - yaRedimidas);

    public static bool Excede(int? maximo, int yaRedimidas, int solicitadas) =>
        maximo is not null && yaRedimidas + solicitadas > maximo.Value;
}
```

Pruebas unitarias en `tests/Lumina.Api.Tests/Redimir/ReglaMaximoPorAsesoraTests.cs`. Ese proyecto ya ve el módulo Redenciones. **No le pongas `[Collection(ColeccionPostgres.Nombre)]`**: sin ese atributo la clase no levanta PostgreSQL y corre en milisegundos. Para correr solo estas pruebas: `dotnet test --filter ReglaMaximoPorAsesora`. Como mínimo:
- `null` nunca excede.
- máx 2, ya 0, pide 2 → no excede.
- máx 2, ya 1, pide 2 → excede.
- máx 2, ya 2, pide 1 → excede.

## 3. Slice `Redimir` (el único que cambia en el servidor)

En `src/Modulos/Lumina.Redenciones/Redimir/RedimirHandler.cs`:

1. Agrega el código en `CodigosConflicto`:
   ```csharp
   public const string MaximoPorAsesora = "MAXIMO_POR_ASESORA";
   ```
2. Entre el paso 4 (asesora activa) y el paso 5 (existencias), agrega lo siguiente. Va **después** del `FOR UPDATE` de la asesora, que ya está en el paso 2:
   ```csharp
   // 4b) Máximo por asesora en la campaña (todas las vías: centro y línea). Se cuenta con el candado de la asesora tomado.
   if (premio.MaxPorAsesora is not null)
   {
       var yaRedimidas = await db.Set<RedencionEntidad>()
           .Where(r => r.Asesora == asesora.Codigo && r.Premio == premio.Premio
                    && r.FechaHora >= vigente!.Inicio && r.FechaHora < vigente.FinExclusivo)
           .SumAsync(r => r.Cantidad, ct);

       if (ReglaMaximoPorAsesora.Excede(premio.MaxPorAsesora, yaRedimidas, solicitud.Cantidad))
       {
           var quedan = ReglaMaximoPorAsesora.Disponibles(premio.MaxPorAsesora, yaRedimidas);
           return Resultados.Conflicto(CodigosConflicto.MaximoPorAsesora,
               $"Puedes redimir hasta {premio.MaxPorAsesora} de {premio.Premio} por campaña; te quedan {quedan}.");
       }
   }
   ```
3. No toques el orden de los candados (idempotencia → asesora → premio) ni muevas el descuento de existencias del final (D-33).

## 4. Pruebas de integración (obligatorias)

Agrégalas en `tests/Lumina.Api.Tests/Redimir/` siguiendo el estilo de `RedimirTests.cs`. Cada prueba usa `postgres.CrearBaseSembradaAsync()` y fija la hora con `api.FijarHora(...)` dentro de C-18 (por ejemplo, el 2026-12-07 a las 09:00). Prepara con SQL un premio de C-18 en CS-PEI con `max_por_asesora = 2` y suficientes existencias, igual que lo hace la prueba de existencias de `RedimirTests.cs`:

```csharp
await using (var db = PostgresFixture.CrearContexto(api.CadenaDeConexion))
{
    await db.Database.ExecuteSqlRawAsync(
        "INSERT INTO premio_centro (campana, centro, premio, descripcion, puntos_unidad, existencias, max_por_asesora) " +
        "VALUES ('C-18', 'CS-PEI', 'PR-501', 'Termo de acero', 100, 50, 2)");
}
```

La asesora AS-20418 sigue activa en C-18 (facturó en C-16) y tiene puntos de sobra para un premio de 100.

| Caso | Esperado |
|---|---|
| Pide 2 con máximo 2 | 201 |
| Ya redimió 1 y pide 2 | 409 `MAXIMO_POR_ASESORA`; la instantánea no cambia |
| Ya redimió 1 **por línea telefónica** (insértala con SQL) y pide 2 | 409 (cuentan todos los canales) |
| Redimió 2 en C-17 y pide 2 en C-18 | 201 (el máximo es por campaña) |
| **Carrera**: dos solicitudes simultáneas de 1 con máximo 1 (`Task.WhenAll`, claves distintas) | Exactamente un 201 y un 409 |
| Inactiva **y** sobre el máximo | 409 `ASESORA_INACTIVA` (respeta el orden) |
| Premio con `max_por_asesora` NULL | Se comporta como hoy |

Corre `dotnet test`: todo debe quedar en verde, incluido el guion del 19 de noviembre, que no debe cambiar porque los premios de C-17 no tienen límite.

## 5. Cliente (tableta, Parte 2)

1. **Catálogo** (`web/src/catalogo.ts`): agrega `maxPorAsesora?: number` a la interfaz `Premio` y cambia la lista al catálogo de C-18 cuando llegue. En `FormRedencion.tsx`, muestra "Máximo N por campaña" junto a la etiqueta de cantidad. Si existe el límite, el botón **+** y el campo no permiten más de `min(3, N)`: cambia `CANTIDAD_MAXIMA` por ese valor en `ajustarCantidad` y en el `max` del input.
2. **Validación en cliente** (`web/src/validacion.ts`), coherente con el servidor: `validarRedencion` recibe el máximo del premio y devuelve un error en `cantidad` si se supera `min(3, N)`. Agrega su prueba en `web/src/pruebas/validacion.test.ts`. El servidor es la fuente de verdad, porque el cliente no sabe cuántas redimió por teléfono.
3. **Manejo del 409 `MAXIMO_POR_ASESORA`:** hoy, en `FormRedencion.tsx`, todo 409 va a `setConflicto(r.mensaje)`, que es un aviso general. Para este código en particular, usa en su lugar `setErrores([{ campo: "cantidad", mensaje: r.mensaje }])` y `cantidadRef.current?.focus()`: así el mensaje queda asociado al campo (`aria-describedby`). `r.codigo` ya viene en la respuesta (`web/src/api.ts`). No borres la selección de la asesora.
4. **Idempotencia:** igual que hoy. Si la asesora corrige la cantidad, es una redención nueva y lleva una **clave nueva**.
5. **Pruebas del cliente:** que se muestre el límite, que el selector se acote, que el 409 se muestre asociado al campo y que la revisión automática de accesibilidad (axe) siga sin violaciones.

## 6. Documentación (parte del "terminado")

- [ ] Una entrada nueva en DECISIONES.md con las decisiones de la sección 0 y sus alternativas.
- [ ] El contrato: `409.codigo` ahora puede ser también `MAXIMO_POR_ASESORA`. **Avisa a quien consuma la API**, porque es una extensión del contrato.
- [ ] Commits pequeños: migración → regla y pruebas → slice y pruebas → cliente → documentación.

## Lista de verificación final

- [ ] `./probar.sh` en verde: unitarias, integración, guion del 19 de noviembre, rendimiento y pruebas del cliente con axe.
- [ ] La migración nueva se aplica sobre una base con datos (`docker compose up` sin `-v`).
- [ ] En Swagger, una redención sobre el máximo devuelve el 409 con un mensaje que dice cuántas quedan.
- [ ] Ninguna prueba existente se modificó para "hacerla pasar".
