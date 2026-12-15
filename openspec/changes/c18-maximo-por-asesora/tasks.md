# Tasks

## 1. Implementación (pendiente)

- [ ] 1.1 Migración: columna `max_por_asesora int NULL` con `CHECK (max_por_asesora IS NULL OR max_por_asesora > 0)`
- [ ] 1.2 En `RedimirHandler`, después del `FOR UPDATE` de la asesora y de `ASESORA_INACTIVA`, contar las unidades de la campaña vigente y devolver 409 `MAXIMO_POR_ASESORA`
- [ ] 1.3 Mensaje del 409 en el cliente
- [ ] 1.4 Pruebas: los tres escenarios de la spec, incluido el de concurrencia con `Task.WhenAll`
