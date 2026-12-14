# Spec Delta

## Purpose

Carga los insumos de 4.1 (calendario, catálogo con existencias, asesoras, lotes y redenciones anteriores) tal como están escritos. Así el sistema parte de un estado conocido y verificable, idéntico para la ejecución y para las pruebas.

## ADDED Requirements

### Requirement: Carga fiel de los datos de 4.1
La carga inicial SHALL registrar sin alterar valores: las 14 campañas del calendario (inicio lunes 00:00, cierre domingo 23:59, hora de Colombia), los 4 premios de C-17 en CS-PEI con puntos por unidad y existencias, las 5 asesoras con centro y última campaña facturada, y los 10 lotes con campaña de origen, puntos y abono. No se agrega ningún otro dato de negocio.

#### Scenario: Conteos tras la carga
- **WHEN** se carga una base vacía
- **THEN** hay 14 campañas; los premios PR-101 (2400/5), PR-205 (900/12), PR-318 (600/1) y PR-422 (150/200) en C-17 CS-PEI; 5 asesoras; y 10 lotes que suman 7470 puntos

### Requirement: Redenciones anteriores con sus consumos
Las 2 redenciones anteriores de AS-10233 SHALL cargarse con sus puntos, canal y fecha. Sus consumos se derivan aplicando la regla de consumo por vencimiento sobre los lotes disponibles en su fecha, sin validar actividad ni existencias, porque su catálogo (C-16) no se carga.

#### Scenario: Consumos derivados
- **WHEN** termina la carga
- **THEN** la redención del 2026-10-26 10:10 (600, centro CS-PEI) consume L-1 600; la del 2026-11-08 21:30 (300, línea telefónica, `centro` null) consume L-1 300; L-1 queda con 200 restantes, L-2 con 800 y L-3 con 1300

### Requirement: Carga repetible
La carga SHALL ser determinista: con la misma base vacía produce el mismo estado. Las pruebas MUST poder cargarla en una base aislada.

#### Scenario: Dos cargas iguales
- **WHEN** se carga dos veces en bases vacías distintas
- **THEN** lotes, existencias y redenciones son idénticos
