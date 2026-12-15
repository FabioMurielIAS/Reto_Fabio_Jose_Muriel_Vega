# Propuesta: C-18 — Máximo de unidades por asesora

> **Estado: propuesto, no implementado.** Es la extensión pedida en la Parte 3. El detalle de dónde y cómo cambiar el código está en `GUIA-EXTENSION.md`.

## Why

A partir de C-18, algunos premios tendrán un máximo de unidades que una misma asesora puede redimir por campaña, para que pocas asesoras no agoten las existencias de un centro.

## What Changes

- Nueva columna `max_por_asesora int NULL` en `premio_centro` (`NULL` = sin máximo), con migración.
- El POST de redención responde 409 `MAXIMO_POR_ASESORA` si las unidades de ese premio ya redimidas por la asesora en la campaña vigente (por cualquier canal), más las pedidas, superan el máximo.
- El conteo se hace **después** del candado `FOR UPDATE` de la asesora, así dos tabletas de la misma asesora no pueden pasarse juntas del máximo.
- Orden de verificación: después de `ASESORA_INACTIVA` y antes de `SIN_EXISTENCIAS`.

## Capabilities

### Modified Capabilities
- `redencion-premios`: agrega la verificación del máximo por asesora.

## Impact

- Migración nueva, cambio en `RedimirHandler`, el mensaje en el cliente y pruebas de concurrencia de la misma asesora.
