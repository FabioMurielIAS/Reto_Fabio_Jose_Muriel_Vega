# Propuesta: Corte 1 — API y persistencia de saldo y redención (CS-PEI)

## Why

El 16 de noviembre de 2026 varias asesoras vieron 0 puntos en las tabletas de CS-PEI: la v1 recalcula el saldo recorriendo toda la historia de movimientos y supera el límite de 8 s del gateway. Este primer corte reemplaza la API de la v1 con un saldo que se lee en tiempo acotado y una redención atómica e idempotente. Es la base sobre la que se montan la pantalla (Parte 2) y la extensión de C-18 (máximo de unidades por asesora).

## What Changes

- Nuevo `GET /api/v1/asesoras/{codigo}/puntos`. Respeta el contrato 4.2 al pie de la letra: `disponible`, `en_transito`, `por_vencer`, `redenciones_recientes` (máx. 10) y `calculado_en`. Visibilidad por rol y centro; cualquier código no permitido o inexistente responde 404.
- Nuevo `POST /api/v1/redenciones`, solo para el rol ASESORA, con la cabecera `Idempotency-Key` (UUID) obligatoria. Consume los puntos de los lotes, primero el que vence antes, y descuenta las existencias del premio en el centro de la sesión. Todo ocurre en una sola transacción: si falla, no queda ningún cambio parcial. Respuestas: 201, 400, 403 y 409 (`SALDO_INSUFICIENTE`, `SIN_EXISTENCIAS`, `ASESORA_INACTIVA`).
- Persistencia de las dos entidades del dominio: **Lote de puntos**, con sus puntos restantes, y **Redención**, con sus consumos por lote. Además se guardan los registros de idempotencia y los datos de referencia (calendario, premios con existencias, asesoras).
- Carga de los datos iniciales de 4.1 tal como están escritos. Las dos redenciones anteriores se reproducen con la misma regla de consumo.
- Sesión simulada con un token Bearer que indica usuario, rol y centro, y un reloj inyectable para fijar "ahora" en las pruebas.
- Pruebas automatizadas que se ejecutan con un solo comando. Incluyen el guion S1…S7 del 19 de noviembre en orden y sobre una sola base sin reiniciar, los bordes y una medición de rendimiento del GET.
- Fuera de alcance: la pantalla de la tableta en React (Parte 2, en un cambio aparte), los archivos INCIDENTE, RIESGOS y GUIA-EXTENSION (Parte 3), otros endpoints o entidades, la identidad corporativa real y el despliegue.

## Capabilities

### New Capabilities
- `saldo-puntos`: cálculo y consulta del saldo de una asesora (disponible, en tránsito, por vencer, redenciones recientes) y las reglas de visibilidad por rol y centro.
- `redencion-premios`: registro de una redención con validación, elegibilidad, consumo de lotes por vencimiento, descuento de existencias, atomicidad, concurrencia e idempotencia.
- `datos-iniciales`: carga de calendario, catálogo con existencias, asesoras, lotes y redenciones anteriores de 4.1, de forma que el estado inicial sea verificable.

### Modified Capabilities
<!-- Ninguna: no hay specs previas en el proyecto. -->

## Requisitos y supuestos

**Requisitos** (salen del enunciado; no son negociables): los contratos de 4.2, los datos de 4.1, las definiciones del glosario 4.3 (asesora activa, tránsito de 48 h, vencimiento a la sexta campaña, consumo por el lote que vence primero, redención inmutable, idempotencia) y los requisitos no funcionales de la sección 6 (GET p95 ≤ 300 ms con 3.000 movimientos, POST p95 ≤ 500 ms con 40 tabletas, sin doble gasto, clave válida por 24 h, trazabilidad por lote, Ley 1581). Están en `specs/`.

**Supuestos** (decisiones propias ante vacíos del enunciado; se registrarán en DECISIONES.md):

| # | Supuesto | Qué cambiaría si es falso |
|---|---|---|
| S-01 | Un lote vence al final del minuto de cierre: es válido hasta `domingo 23:59:59-05:00` inclusive y vencido desde el lunes 00:00. | Cambia el borde de la prueba de vencimiento. |
| S-02 | Un lote está disponible desde `abonado + 48 h` exactas, inclusive. | Cambia el borde de la prueba de tránsito. |
| S-03 | Si dos lotes vencen a la vez, se consume primero el de abono más antiguo y, si siguen empatados, el de menor código. | Solo cambia el orden de `consumos`. |
| S-04 | Orden de verificación del POST: 401 → 403 → 400 (forma del cuerpo y clave) → idempotencia → 400 (premio fuera del catálogo vigente) → `ASESORA_INACTIVA` → `SIN_EXISTENCIAS` → `SALDO_INSUFICIENTE`. *(Sincronizado: el catálogo se movió después de la idempotencia al implementar, D-28.)* | Cambia el código que se devuelve cuando hay más de una falla a la vez. |
| S-05 | Las redenciones anteriores se cargan aplicando el mismo consumo por vencimiento en su fecha, sin validar actividad ni existencias (catálogo de C-16 no cargado). Resultado: L-1 queda con 200 puntos, que vencen el 8 de noviembre. | Si soporte trae los consumos reales, se cargan esos. |
| S-06 | La redención por línea telefónica se guarda con `centro: null`. | Usar un centro ficticio, por ejemplo `LINEA`. |
| S-07 | Solo se guarda la respuesta 201 asociada a la clave de idempotencia, en la misma transacción. Un 409 no deja rastro y un reintento se vuelve a evaluar. | Habría que persistir también los 409 fuera de la transacción revertida. |
| S-08 | La clave se asocia a la asesora. Si la misma clave llega con otro cuerpo, responde 400 con `campo: "Idempotency-Key"`. Después de 24 h la clave puede reutilizarse como nueva. | Otro código de error (por ejemplo 422), que no está en el contrato. |
| S-09 | Sin token o con un token inválido, responde 401 (el contrato no lo define). | — |
| S-10 | `por_vencer` lista solo los lotes disponibles con puntos restantes, ordenados por fecha de vencimiento ascendente. Los lotes en tránsito van solo en `en_transito`. | Cambia la forma del GET. |
| S-11 | El id de la redención es legible y secuencial (`RD-000001`), porque la pantalla lo muestra como "número de redención". | Usar un UUID. |
| S-12 | La asesora y el auxiliar se identifican por el token. El cuerpo del POST no lleva asesora, así que nadie puede redimir por otra. | — |
| S-13 | Stack aprobado: .NET 10 (SDK 10.0.405 de la máquina) con ASP.NET Core y EF Core 10, PostgreSQL 17 en Docker y React para la Parte 2. | Si no fuera aprobado, se cambia el adaptador o el lenguaje; las reglas y las specs no cambian. |
| S-14 | *(Agregado al implementar.)* Si la última campaña facturada es la campaña en curso, la asesora se considera activa. | Sería inactiva hasta que cierre la campaña en curso; ninguna asesora de los datos cae en este caso. |

## Impact

- El repositorio está vacío: este corte crea la solución .NET (API y pruebas), el esquema y la semilla, `docker-compose.yml` (con `db` y `api`; `web` se suma en la Parte 2) y el README.
- Dependencias de ejecución: el .NET 10 SDK y Docker en marcha. Las pruebas levantan PostgreSQL con Testcontainers. La medición de rendimiento se hizo como prueba xUnit en vez de k6, por tiempo (D-34).
- Las APIs nuevas son exactamente las dos del contrato 4.2; no se agregan más.
- DECISIONES.md recibe los supuestos S-01 a S-14 y las decisiones del diseño.
