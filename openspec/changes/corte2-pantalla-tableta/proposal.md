# Propuesta: Corte 2 — Pantalla de la tableta (React)

> **Nota de proceso (honesta):** a diferencia del corte 1, este cambio **se documentó después de implementar** la pantalla, por falta de tiempo dentro de los 120 minutos. Los requisitos salen del enunciado (Parte 2) y los escenarios corresponden uno a uno con las pruebas de `web/src/pruebas/`. Ver DECISIONES D-41.

## Why

En el incidente del 16 de noviembre la tableta mostró "0 puntos" cuando el saldo no respondió, y las asesoras se fueron sin redimir. La pantalla tiene que mostrar el saldo real o decir que no se pudo, y redimir sin duplicar aunque la red falle. La tableta es compartida, así que no puede dejar datos de una asesora a la vista de la siguiente.

## What Changes

- Aplicación React + Vite + TypeScript en `web/` que consume los dos endpoints del corte 1 a través del proxy de Vite.
- Vista de la asesora: saldo (disponible, en tránsito, por vencer) y formulario de redención con validación en el cliente, total en puntos y confirmación con el número de redención.
- Vista del auxiliar: consulta por código de asesora, sin formulario de redención.
- Idempotencia en el cliente: una clave por intento; un envío incierto bloquea el formulario y solo permite reintentar con la misma clave.
- Privacidad: datos solo en memoria; aviso a los 40 s y cierre de sesión a los 60 s sin actividad.
- Accesibilidad: errores asociados a su campo, `role=alert`/`alertdialog`, revisión automática con axe.
- Fuera de alcance: la identidad corporativa real (se usa `/dev/sesion`, solo en Development), servir la tableta desde compose y el modo sin conexión.

## Capabilities

### New Capabilities
- `pantalla-tableta`: consulta de saldo y redención desde la tableta compartida del centro.

### Modified Capabilities
<!-- Ninguna: consume `saldo-puntos` y `redencion-premios` sin cambiarlos. -->

## Impact

- Nuevo directorio `web/` (Node 20+). Pruebas con Vitest, Testing Library, jsdom y axe-core.
- La API agrega `/dev/sesion`, registrado solo en Development (D-39).
