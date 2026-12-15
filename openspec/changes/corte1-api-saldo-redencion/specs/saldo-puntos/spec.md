# Spec Delta

## Purpose

Permite que una asesora, o el auxiliar de su centro, consulte en tiempo acotado el saldo de Puntos Lumina: disponible, en tránsito, por vencer y redenciones recientes. Es la base para decidir una redención en la tableta.

## ADDED Requirements

### Requirement: Contrato de la consulta de saldo
`GET /api/v1/asesoras/{codigo}/puntos` SHALL responder 200 con exactamente los campos del contrato 4.2: `asesora`, `disponible`, `en_transito[] {lote, puntos, disponible_desde}`, `por_vencer[] {lote, puntos, vence}`, `redenciones_recientes[]` (forma `Redencion`) y `calculado_en`. Las fechas MUST ir en ISO 8601 con desfase `-05:00`.

#### Scenario: Forma de la respuesta
- **WHEN** AS-10233 consulta su saldo el 2026-11-19 a las 08:12
- **THEN** recibe 200 con los seis campos del contrato y `calculado_en` = `2026-11-19T08:12:00-05:00`

### Requirement: Saldo disponible
El campo `disponible` SHALL ser la suma de los puntos restantes de los lotes de la asesora que ya salieron de tránsito y no han vencido en el instante de la consulta. No SHALL contar lotes en tránsito ni puntos vencidos.

#### Scenario: Saldo de AS-10233 antes de S1
- **WHEN** AS-10233 consulta su saldo el 2026-11-19 a las 08:10, con los datos iniciales cargados
- **THEN** `disponible` = 2100 (L-3 1300 + L-2 800). No cuentan L-1 (200 restantes, vencidos el 2026-11-08) ni L-4 (700 en tránsito)

#### Scenario: Puntos vencidos no cuentan
- **WHEN** AS-31507 consulta su saldo el 2026-11-19
- **THEN** `disponible` = 820 (L-7). L-8 (C-09, 300 puntos) venció al cierre de C-15 y no aparece ni en `disponible` ni en `por_vencer`

### Requirement: Puntos en tránsito
Un lote SHALL estar en tránsito desde su abono hasta 48 horas después; `disponible_desde` = abono + 48 h. Los lotes en tránsito SHALL listarse en `en_transito` con sus puntos restantes y no en `por_vencer`.

#### Scenario: L-4 en tránsito
- **WHEN** AS-10233 consulta el 2026-11-19 a las 08:10
- **THEN** `en_transito` = `[{lote: "L-4", puntos: 700, disponible_desde: "2026-11-20T15:00:00-05:00"}]`

#### Scenario: Borde de las 48 horas
- **WHEN** AS-10233 consulta el 2026-11-20 a las 14:59:59 y luego a las 15:00:00
- **THEN** en la primera consulta L-4 está en `en_transito`; en la segunda está en `por_vencer` y suma a `disponible`

### Requirement: Vencimiento de lotes
Los puntos restantes de un lote SHALL vencer al cierre de la sexta campaña posterior a su campaña de origen, contada sobre el calendario de 4.1 (que cruza de año: C-18 de 2026 va seguida de C-01 de 2027). Después de ese cierre MUST dejar de contar.

#### Scenario: Fechas de vencimiento derivadas
- **WHEN** se calculan los vencimientos de los lotes iniciales
- **THEN** vencen al cierre de: L-1 (C-10) → C-16, 2026-11-08; L-3 (C-11) → C-17, 2026-11-29; L-2 (C-12) → C-18, 2026-12-20; L-5 (C-13) → C-01/2027, 2027-01-10; L-9 (C-14) → C-02/2027, 2027-01-31; L-6 y L-7 (C-15) → C-03/2027, 2027-02-21; L-4 y L-10 (C-16) → C-04/2027, 2027-03-14; L-8 (C-09) → C-15, 2026-10-18

#### Scenario: Borde del cierre de campaña
- **WHEN** AS-10233 consulta el 2026-11-29 a las 23:59:59 y luego el 2026-11-30 a las 00:00:00, sin redenciones intermedias que consuman L-3
- **THEN** en la primera consulta L-3 cuenta; en la segunda ya no cuenta

### Requirement: Puntos por vencer
`por_vencer` SHALL listar cada lote disponible con puntos restantes mayores que cero, con esos puntos y su `vence`, ordenado por `vence` ascendente.

#### Scenario: Por vencer antes y después de S2
- **WHEN** AS-10233 consulta a las 08:12 y de nuevo después de S2 (08:14)
- **THEN** primero `por_vencer` = `[L-3 1300 vence 2026-11-29, L-2 800 vence 2026-12-20]`; después `por_vencer` = `[L-2 300 vence 2026-12-20]`

### Requirement: Redenciones recientes
`redenciones_recientes` SHALL incluir como máximo las 10 redenciones más recientes de la asesora, de la más nueva a la más antigua, sin importar el canal, cada una con la forma `Redencion` y sus `consumos`.

#### Scenario: Historia de AS-10233
- **WHEN** AS-10233 consulta antes de S2
- **THEN** `redenciones_recientes` contiene 2 redenciones: la del 2026-11-08 21:30 (300 puntos) y la del 2026-10-26 10:10 (600 puntos), en ese orden

#### Scenario: Tope de 10
- **WHEN** una asesora tiene 12 redenciones
- **THEN** la respuesta trae solo las 10 más recientes

### Requirement: Visibilidad por rol y centro
Con rol ASESORA, el usuario SHALL ver solo su propio código. Con rol AUXILIAR_CENTRO, SHALL ver solo asesoras de su centro. Cualquier otro código MUST responder 404 con el mismo cuerpo que un código inexistente, sin revelar si la asesora existe (Ley 1581).

#### Scenario: Asesora consulta a otra
- **WHEN** AS-20418 pide `/asesoras/AS-10233/puntos`
- **THEN** recibe 404, idéntico al de `/asesoras/AS-99999/puntos`

#### Scenario: Auxiliar de CS-PEI
- **WHEN** un AUXILIAR_CENTRO de CS-PEI consulta AS-10233 y luego AS-45110 (de CS-MZL)
- **THEN** recibe 200 para AS-10233 y 404 para AS-45110

#### Scenario: Asesora inactiva sí consulta
- **WHEN** AS-40962 (inactiva) consulta su saldo el 2026-11-19
- **THEN** recibe 200 con `disponible` = 900 (L-9)

### Requirement: Autenticación obligatoria
Toda petición SHALL llevar `Authorization: Bearer <token>` de una sesión válida que identifique usuario, rol y centro. Sin token o con un token inválido, MUST responder 401 sin datos de la asesora.

#### Scenario: Sin token
- **WHEN** se llama al GET sin cabecera Authorization
- **THEN** responde 401

### Requirement: Sin caché de datos personales
Toda respuesta bajo `/api` SHALL llevar `Cache-Control: no-store`, para que la tableta compartida ni ningún intermediario guarden el saldo de una asesora (Ley 1581).

#### Scenario: Cabecera en la consulta
- **WHEN** una asesora consulta su saldo
- **THEN** la respuesta lleva `Cache-Control: no-store`

### Requirement: Rendimiento de la consulta
El GET SHALL tener p95 ≤ 300 ms para una asesora con el equivalente a 3.000 movimientos de historia. Su costo no MUST crecer con la historia completa de la asesora: solo con sus lotes vigentes y sus 10 redenciones más recientes.

#### Scenario: Medición con historia larga
- **WHEN** se mide el GET de una asesora sintética con 3.000 movimientos equivalentes (lotes y redenciones con consumos)
- **THEN** el p95 medido es ≤ 300 ms
