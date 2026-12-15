# Spec Delta

## Purpose

Pantalla de la tableta compartida del centro: la asesora ve su saldo y redime; el auxiliar consulta el saldo de las asesoras de su centro.

## ADDED Requirements

### Requirement: El error de saldo nunca se muestra como cero
Si la consulta del saldo falla, la pantalla SHALL decir que no se pudo consultar y ofrecer reintentar. MUST NOT mostrar "0 puntos" ni ningún número en su lugar.

#### Scenario: Falla la consulta del saldo
- **WHEN** el GET de saldo responde 500 o no responde
- **THEN** la pantalla muestra un aviso de error con la opción de reintentar y no muestra "0"

### Requirement: Vista del saldo
La pantalla SHALL mostrar el disponible, los puntos en tránsito con la fecha en que estarán disponibles y los puntos por vencer con su fecha de vencimiento.

#### Scenario: Saldo con tránsito y vencimientos
- **WHEN** la asesora entra y el GET responde 200
- **THEN** ve el disponible, el tránsito con su fecha y lo que vence con su fecha

### Requirement: Validación del formulario en el cliente
El formulario SHALL validar premio (del catálogo vigente) y cantidad (1 a 3) antes de llamar a la API, mostrar el total en puntos y asociar cada error a su campo (`aria-describedby`). Los errores 400 del servidor SHALL mostrarse en el campo que indican.

#### Scenario: Cantidad inválida
- **WHEN** la asesora pide 4 unidades
- **THEN** ve el error junto al campo cantidad y no se llama a la API

#### Scenario: Error 400 del servidor
- **WHEN** el POST responde 400 con `campo: "premio"`
- **THEN** el mensaje aparece asociado al campo premio

### Requirement: Confirmación y conflictos
Ante un 201 la pantalla SHALL mostrar el número de redención, los puntos usados y el saldo restante. Ante un 409 SHALL mostrar un mensaje que diga qué hacer.

#### Scenario: Redención registrada
- **WHEN** el POST responde 201
- **THEN** se ven el número `RD-…`, los puntos usados y el saldo restante

#### Scenario: Conflicto
- **WHEN** el POST responde 409 `SIN_EXISTENCIAS`
- **THEN** se ve un mensaje que explica el motivo y qué hacer

### Requirement: Idempotencia en el cliente
Cada intento de redención SHALL generar una clave nueva. Si el envío queda incierto (error de red o 5xx), el formulario SHALL bloquearse y solo permitir "Reintentar" con la misma clave.

#### Scenario: Reintento tras una falla
- **WHEN** el primer envío falla por red y la asesora pulsa Reintentar
- **THEN** el segundo envío lleva la misma `Idempotency-Key`

#### Scenario: Redención nueva
- **WHEN** después de un 201 la asesora inicia otra redención
- **THEN** el envío lleva una clave distinta

### Requirement: Privacidad en tableta compartida
Los datos de la asesora SHALL vivir solo en memoria, sin `localStorage` ni `sessionStorage`. Tras 40 s sin actividad SHALL avisar (`role=alertdialog`) y a los 60 s SHALL cerrar la sesión y borrar los datos de la pantalla.

#### Scenario: Inactividad
- **WHEN** pasan 60 s sin actividad
- **THEN** se vuelve a la pantalla de ingreso y no queda el saldo en el DOM ni en el almacenamiento

### Requirement: Rol auxiliar
El auxiliar SHALL consultar por código de asesora y MUST NOT ver el formulario de redención.

#### Scenario: Auxiliar consulta
- **WHEN** el auxiliar consulta AS-20418
- **THEN** ve el saldo y no ve el formulario

### Requirement: Accesibilidad
Las pantallas de ingreso y de la asesora SHALL pasar la revisión automática de axe sin violaciones (el contraste no se mide en jsdom).

#### Scenario: Revisión automática
- **WHEN** se ejecuta axe sobre la pantalla de ingreso y la de la asesora
- **THEN** no hay violaciones
