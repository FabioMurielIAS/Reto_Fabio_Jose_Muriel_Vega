# Spec Delta

## Purpose

Registra el cambio de Puntos Lumina por unidades de un premio en el centro de la sesión. Consume puntos por orden de vencimiento y descuenta existencias, de forma atómica, sin doble gasto e idempotente frente a reenvíos de la tableta.

## ADDED Requirements

### Requirement: Solo la asesora redime
`POST /api/v1/redenciones` SHALL aceptar solo sesiones con rol ASESORA y redimir siempre a nombre de la asesora del token. Otro rol MUST recibir 403. El cuerpo no lleva código de asesora.

#### Scenario: Auxiliar intenta redimir
- **WHEN** un AUXILIAR_CENTRO de CS-PEI envía un POST válido
- **THEN** recibe 403 y no cambia nada

### Requirement: Validación de la solicitud
El cuerpo SHALL tener `premio`, del catálogo de la campaña vigente en el centro de la sesión, y `cantidad`, un entero de 1 a 3. La cabecera `Idempotency-Key` SHALL ser obligatoria y un UUID. Cada violación MUST responder 400 `{errores:[{campo, mensaje}]}`, que indica qué corregir.

#### Scenario: Cantidad fuera de rango
- **WHEN** AS-10233 envía `cantidad` 0, 4, 1.5 o "2"
- **THEN** recibe 400 con un error en `campo: "cantidad"`

#### Scenario: Premio fuera del catálogo vigente
- **WHEN** AS-10233 envía `premio: "PR-133"` (catálogo de C-16) el 2026-11-19
- **THEN** recibe 400 con un error en `campo: "premio"`

#### Scenario: Clave ausente o inválida
- **WHEN** el POST llega sin `Idempotency-Key` o con un valor que no es UUID
- **THEN** recibe 400 con un error en `campo: "Idempotency-Key"`

### Requirement: Solo asesoras activas redimen
La redención SHALL exigir que la asesora tenga pedido facturado en al menos una de las dos últimas campañas cerradas en el instante de la redención. Si no lo tiene, MUST responder 409 `ASESORA_INACTIVA`. La campaña vigente no cuenta como cerrada.

#### Scenario: AS-40962 inactiva
- **WHEN** el 2026-11-19 (las cerradas son C-16 y C-15) AS-40962, con último pedido en C-14, redime
- **THEN** recibe 409 `ASESORA_INACTIVA`

### Requirement: Existencias suficientes
La redención SHALL exigir que las existencias del premio en el centro de la sesión sean ≥ `cantidad`. Si no lo son, MUST responder 409 `SIN_EXISTENCIAS`.

#### Scenario: Última unidad ya entregada
- **WHEN** PR-318 tiene 0 existencias en CS-PEI y AS-31507 pide 1
- **THEN** recibe 409 `SIN_EXISTENCIAS`

### Requirement: Saldo suficiente
Los puntos de la redención (`puntos por unidad × cantidad`) SHALL ser ≤ al saldo disponible en ese instante (lotes fuera de tránsito y no vencidos). Si no lo son, MUST responder 409 `SALDO_INSUFICIENTE`.

#### Scenario: Puntos en tránsito no alcanzan
- **WHEN** AS-10233 (disponible 2100, 700 en tránsito) pide PR-101 × 1 (2400)
- **THEN** recibe 409 `SALDO_INSUFICIENTE`

### Requirement: Orden de verificación
Ante varias fallas a la vez, SHALL reportarse la primera en este orden: 401, 403, 400 de forma (cuerpo y clave), idempotencia, 400 de premio fuera del catálogo vigente, `ASESORA_INACTIVA`, `SIN_EXISTENCIAS`, `SALDO_INSUFICIENTE`.

#### Scenario: Inactiva y sin existencias
- **WHEN** una asesora inactiva pide un premio sin existencias
- **THEN** recibe 409 `ASESORA_INACTIVA`

#### Scenario: Reenvío después del cambio de campaña
- **WHEN** una redención exitosa se reenvía con la misma clave, dentro de 24 h, cuando su premio ya no está en el catálogo vigente
- **THEN** recibe la misma respuesta 201 original y no un 400 de catálogo

### Requirement: Consumo de lotes por vencimiento
La redención SHALL consumir puntos de los lotes disponibles, empezando por el de `vence` más próximo (sin importar el orden de abono ni el código del lote), y SHALL tomar de cada lote lo necesario hasta cubrir el total. Ante un empate en `vence`, va primero el abono más antiguo y luego el menor código.

#### Scenario: L-3 antes que L-2
- **WHEN** AS-10233 redime 1800 puntos con L-3 (1300, vence 2026-11-29, abonado el 2026-09-02) y L-2 (800, vence 2026-12-20, abonado el 2026-08-25)
- **THEN** los consumos son L-3 1300 y luego L-2 500, y L-2 queda con 300

### Requirement: Trazabilidad de consumos
Cada redención SHALL conservar sus `consumos` `[{lote, puntos, vence}]`, cuya suma MUST ser igual a `puntos`. Una redención registrada no SHALL anularse ni modificarse.

#### Scenario: Suma de consumos
- **WHEN** se registra cualquier redención
- **THEN** la suma de `consumos[].puntos` es igual a `puntos` y los consumos persisten sin cambios

### Requirement: Respuesta de redención registrada
Si se registra, SHALL responder 201 con `Redencion`: `id`, `asesora`, `centro` (el de la sesión), `premio`, `cantidad`, `puntos`, `consumos`, `saldo_disponible` (después de redimir) y `fecha_hora` (instante del registro, `-05:00`). Las existencias del premio en el centro MUST bajar en `cantidad`.

#### Scenario: Redención exitosa
- **WHEN** AS-20418 redime PR-318 × 1 el 2026-11-19 a las 08:30
- **THEN** recibe 201 con `puntos` 600, `consumos` `[L-5 600]`, `saldo_disponible` 450 y `centro` "CS-PEI", y las existencias de PR-318 pasan de 1 a 0

### Requirement: Atomicidad
Los cambios de una redención (lotes, existencias, redención con consumos y registro de idempotencia) SHALL aplicarse todos o ninguno. Un 4xx o un error interno MUST dejar lotes y existencias exactamente como estaban.

#### Scenario: 409 sin cambios
- **WHEN** S4 falla con `SIN_EXISTENCIAS`
- **THEN** L-7 sigue con 820 y no existe ninguna redención nueva de AS-31507

#### Scenario: Falla a mitad de la escritura
- **WHEN** se fuerza un error después de descontar existencias y antes de guardar la redención
- **THEN** responde 5xx y las existencias, los lotes y las redenciones quedan como antes

### Requirement: Sin doble gasto concurrente
Dos redenciones simultáneas no SHALL gastar los mismos puntos ni la misma unidad de premio.

#### Scenario: Carrera por la última unidad
- **WHEN** dos asesoras activas con saldo suficiente piden a la vez la única unidad de un premio
- **THEN** exactamente una recibe 201, la otra 409 `SIN_EXISTENCIAS`, y las existencias quedan en 0, nunca negativas

#### Scenario: Carrera por los mismos puntos
- **WHEN** una asesora con 820 disponibles envía a la vez dos solicitudes distintas de 450 puntos
- **THEN** exactamente una recibe 201, la otra 409 `SALDO_INSUFICIENTE`, y ningún lote queda negativo

### Requirement: Idempotencia
Una solicitud con la misma `Idempotency-Key` y el mismo cuerpo, de la misma asesora, dentro de las 24 horas, SHALL devolver la respuesta 201 original (mismo `id`, `saldo_disponible` y `fecha_hora`) sin registrar otra redención ni tocar lotes o existencias. Si la clave llega con otro cuerpo, MUST responder 400 en `campo: "Idempotency-Key"`. Los 409 no se guardan.

#### Scenario: Reenvíos simultáneos
- **WHEN** la tableta envía dos veces a la vez la misma clave y el mismo cuerpo
- **THEN** se registra una sola redención y ambas respuestas tienen el mismo `id`

#### Scenario: Misma clave, otro cuerpo
- **WHEN** se reusa la clave de S2 con `cantidad: 1`
- **THEN** recibe 400 en `Idempotency-Key` y no cambia nada

### Requirement: Secuencia del 19 de noviembre
Sobre una sola base con los datos iniciales, sin reiniciarla, las solicitudes S1–S7 ejecutadas en orden y con el reloj en su hora SHALL producir exactamente los resultados de los escenarios siguientes.

#### Scenario: S1 08:10 AS-10233 PR-101 × 1
- **WHEN** se envía S1
- **THEN** 409 `SALDO_INSUFICIENTE` (2400 > 2100) y PR-101 sigue en 5

#### Scenario: S2 08:14 AS-10233 PR-205 × 2
- **WHEN** se envía S2 con la clave K2
- **THEN** 201 con `puntos` 1800, `consumos` `[L-3 1300 vence 2026-11-29, L-2 500 vence 2026-12-20]` y `saldo_disponible` 300; PR-205 pasa de 12 a 10

#### Scenario: S3 08:30 AS-20418 PR-318 × 1
- **WHEN** se envía S3
- **THEN** 201 con `consumos` `[L-5 600]` y `saldo_disponible` 450; PR-318 pasa de 1 a 0

#### Scenario: S4 08:31 AS-31507 PR-318 × 1
- **WHEN** se envía S4
- **THEN** 409 `SIN_EXISTENCIAS` (tiene saldo 820, pero no quedan unidades) y L-7 sigue en 820

#### Scenario: S5 08:45 AS-40962 PR-422 × 1
- **WHEN** se envía S5
- **THEN** 409 `ASESORA_INACTIVA`; PR-422 sigue en 200 y L-9 en 900

#### Scenario: S6 09:02 AS-31507 PR-422 × 3
- **WHEN** se envía S6
- **THEN** 201 con `puntos` 450, `consumos` `[L-7 450]` y `saldo_disponible` 370; PR-422 pasa de 200 a 197

#### Scenario: S7 09:20 reenvío de S2 con K2
- **WHEN** se reenvía S2 con la misma clave y el mismo cuerpo
- **THEN** responde 201 con el mismo cuerpo que S2 (mismo `id`, `fecha_hora` 08:14, `saldo_disponible` 300); PR-205 sigue en 10 y AS-10233 sigue con 300 disponibles

#### Scenario: Estado final tras S7
- **WHEN** termina S7
- **THEN** restantes: L-1 200 (vencido), L-2 300, L-3 0, L-4 700 (en tránsito), L-5 50, L-6 400, L-7 370, L-8 300 (vencido), L-9 900, L-10 500; existencias en CS-PEI: PR-101 5, PR-205 10, PR-318 0, PR-422 197; hay 3 redenciones nuevas (S2, S3, S6) y 5 en total

### Requirement: Rendimiento de la redención
El POST SHALL tener p95 ≤ 500 ms con 40 tabletas concurrentes.

#### Scenario: Carga de 40 tabletas
- **WHEN** 40 clientes concurrentes envían redenciones válidas
- **THEN** el p95 medido es ≤ 500 ms y no hay existencias ni lotes negativos
