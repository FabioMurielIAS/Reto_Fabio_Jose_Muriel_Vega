# Tasks

> Documentado después de implementar (ver la nota del proposal). Cada tarea apunta a su commit y prueba.

## 1. Cliente

- [x] 1.1 Crear `web/` con React + Vite + TypeScript y proxy a la API (commit d7d5c31)
- [x] 1.2 Pantallas de ingreso, asesora y auxiliar; vista de saldo que nunca muestra 0 ante un error
- [x] 1.3 Formulario de redención con validación, total, confirmación y mensajes de 409
- [x] 1.4 Clave de idempotencia por intento y bloqueo con "Reintentar" ante un envío incierto
- [x] 1.5 Aviso a los 40 s y cierre a los 60 s sin actividad; datos solo en memoria
- [x] 1.6 `/dev/sesion` solo en Development (commit a479e19)

## 2. Pruebas

- [x] 2.1 Vitest + Testing Library + axe: 24 pruebas en `web/src/pruebas/` que cubren los escenarios de la spec (commit 9a6cef7)
