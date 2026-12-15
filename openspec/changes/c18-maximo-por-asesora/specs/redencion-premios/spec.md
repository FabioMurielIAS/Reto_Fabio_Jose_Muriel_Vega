# Spec Delta

## ADDED Requirements

### Requirement: Máximo de unidades por asesora
Si el premio tiene `max_por_asesora` en el centro, la suma de unidades de ese premio ya redimidas por la asesora en la campaña vigente, por cualquier canal, más las pedidas MUST NOT superarlo; si lo supera, SHALL responder 409 `MAXIMO_POR_ASESORA` sin cambios. Se verifica después de `ASESORA_INACTIVA` y antes de `SIN_EXISTENCIAS`.

#### Scenario: Supera el máximo
- **WHEN** un premio tiene máximo 2, la asesora ya redimió 2 en la campaña vigente y pide 1 más
- **THEN** recibe 409 `MAXIMO_POR_ASESORA` y nada cambia

#### Scenario: Dos tabletas de la misma asesora a la vez
- **WHEN** con máximo 2 y 1 ya redimida, la misma asesora envía dos solicitudes simultáneas de 1 unidad
- **THEN** exactamente una responde 201 y la otra 409 `MAXIMO_POR_ASESORA`

#### Scenario: Premio sin máximo
- **WHEN** `max_por_asesora` es NULL
- **THEN** el comportamiento es el del corte 1
