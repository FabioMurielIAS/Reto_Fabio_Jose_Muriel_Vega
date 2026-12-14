# Prueba técnica — Desarrollador de Software (full-stack) — DS-FS-20261119-ohe7

## 1. Antes de empezar

- Tienes 120 minutos desde que abres este documento. Registra en DECISIONES.md la hora de inicio, la hora en que terminaste la Parte 1 y la hora de fin.
- Lee todo el enunciado antes de empezar. Las tres partes son obligatorias.
- Tiempo sugerido: Parte 1 30 min · Parte 2 25 min · Parte 3 20 min · DECISIONES.md 12 min.
- Si el tiempo no alcanza, trabaja en este orden: Parte 1, Parte 2, Parte 3. Entrega lo que tengas y explica en DECISIONES.md qué faltó y cómo lo resolverías.
- No se espera: más de un corte vertical; diseño visual propio de alta fidelidad; despliegue en la nube; integración con proveedores reales de autenticación; más endpoints, pantallas o entidades de los indicados.
- Si algo es ambiguo, no preguntes: decide, documenta el supuesto en DECISIONES.md y sigue.
- Se valora la solución más adecuada para el contexto descrito: rendimiento, seguridad, mantenibilidad y buenas prácticas. Que funcione no basta.

## 2. Contexto de negocio

Lumina Hogar S. A. S. vende cosméticos y artículos para el hogar por catálogo en el Eje Cafetero. 41.000 asesoras independientes le compran y revenden; cada campaña dura tres semanas.

Por cada pedido pagado, la asesora recibe puntos del programa Puntos Lumina, que cambia por premios en tabletas de autoservicio de los centros de servicio o por la línea telefónica. La segunda semana de cada campaña es la Semana de premios: en el centro de Pereira se forman filas de hasta 40 asesoras frente a cuatro tabletas compartidas. El 38 % de las asesoras tiene más de 55 años; muchas usan el lector de pantalla o la ampliación y leen el catálogo de premios con calma antes de elegir.

El lunes 16 de noviembre de 2026, primer día de la Semana de premios de C-17, varias asesoras vieron 0 puntos en la tableta. La empresa reemplaza la v1, empezando por el centro CS-PEI (Pereira).

## 3. Objetivo

Construir el corte vertical (API, persistencia y pantalla de la tableta) que muestra el saldo de puntos y registra la redención de un premio; analizar el incidente del 16 de noviembre y los riesgos, y dejar el corte extensible.

## 4. Datos iniciales y glosario

Estos son los únicos insumos de la prueba. No necesitas buscar información externa.

### 4.1 Datos de ejemplo

Centro CS-PEI, Pereira (Risaralda). Datos sintéticos. Fechas y horas en hora de Colombia.

Calendario de campañas:

| Campaña | Inicio (lunes 00:00) | Cierre (domingo 23:59) |
|---|---|---|
| C-09 de 2026 | 25 may 2026 | 14 jun 2026 |
| C-10 de 2026 | 15 jun 2026 | 5 jul 2026 |
| C-11 de 2026 | 6 jul 2026 | 26 jul 2026 |
| C-12 de 2026 | 27 jul 2026 | 16 ago 2026 |
| C-13 de 2026 | 17 ago 2026 | 6 sep 2026 |
| C-14 de 2026 | 7 sep 2026 | 27 sep 2026 |
| C-15 de 2026 | 28 sep 2026 | 18 oct 2026 |
| C-16 de 2026 | 19 oct 2026 | 8 nov 2026 |
| C-17 de 2026 | 9 nov 2026 | 29 nov 2026 |
| C-18 de 2026 | 30 nov 2026 | 20 dic 2026 |
| C-01 de 2027 | 21 dic 2026 | 10 ene 2027 |
| C-02 de 2027 | 11 ene 2027 | 31 ene 2027 |
| C-03 de 2027 | 1 feb 2027 | 21 feb 2027 |
| C-04 de 2027 | 22 feb 2027 | 14 mar 2027 |

Premios de C-17 en CS-PEI:

| Premio | Descripción | Puntos por unidad | Existencias en CS-PEI |
|---|---|---|---|
| PR-101 | Licuadora de 3 velocidades | 2.400 | 5 |
| PR-205 | Juego de toallas x 4 | 900 | 12 |
| PR-318 | Set de maquillaje de viaje | 600 | 1 |
| PR-422 | Bono de flete en el pedido de C-18 | 150 | 200 |

Asesoras de ejemplo:

| Asesora | Centro | Última campaña con pedido facturado |
|---|---|---|
| AS-10233 | CS-PEI | C-16 de 2026 |
| AS-20418 | CS-PEI | C-16 de 2026 |
| AS-31507 | CS-PEI | C-15 de 2026 |
| AS-40962 | CS-PEI | C-14 de 2026 |
| AS-45110 | CS-MZL | C-16 de 2026 |

Lotes de puntos:

| Lote | Asesora | Campaña de origen | Puntos | Abonado |
|---|---|---|---|---|
| L-1 | AS-10233 | C-10 de 2026 | 1.100 | 2026-07-14 10:20 |
| L-2 | AS-10233 | C-12 de 2026 | 800 | 2026-08-25 16:05 |
| L-3 | AS-10233 | C-11 de 2026 | 1.300 | 2026-09-02 11:40 |
| L-4 | AS-10233 | C-16 de 2026 | 700 | 2026-11-18 15:00 |
| L-5 | AS-20418 | C-13 de 2026 | 650 | 2026-09-21 09:30 |
| L-6 | AS-20418 | C-15 de 2026 | 400 | 2026-10-27 14:10 |
| L-7 | AS-31507 | C-15 de 2026 | 820 | 2026-10-30 17:45 |
| L-8 | AS-31507 | C-09 de 2026 | 300 | 2026-06-30 08:15 |
| L-9 | AS-40962 | C-14 de 2026 | 900 | 2026-10-02 12:00 |
| L-10 | AS-45110 | C-16 de 2026 | 500 | 2026-11-12 09:00 |

Redenciones anteriores:

| Asesora | Premio | Puntos | Canal | Fecha y hora |
|---|---|---|---|---|
| AS-10233 | PR-133 × 1 (catálogo de C-16) | 600 | Centro CS-PEI | 2026-10-26 10:10 |
| AS-10233 | PR-422 × 2 (catálogo de C-16) | 300 | Línea telefónica | 2026-11-08 21:30 |

Solicitudes en las tabletas de CS-PEI el 19 de noviembre de 2026, en este orden:

| Solicitud | Sesión | Premio × cantidad | Hora |
|---|---|---|---|
| S1 | AS-10233 | PR-101 × 1 | 08:10 |
| S2 | AS-10233 | PR-205 × 2 | 08:14 |
| S3 | AS-20418 | PR-318 × 1 | 08:30 |
| S4 | AS-31507 | PR-318 × 1 | 08:31 |
| S5 | AS-40962 | PR-422 × 1 | 08:45 |
| S6 | AS-31507 | PR-422 × 3 | 09:02 |
| S7 | la tableta reenvía S2 con la misma clave de idempotencia | | 09:20 |

Operación: 41.000 asesoras, seis centros con cuatro tabletas cada uno; en la Semana de premios se registran unas 9.000 redenciones por día, el 60 % entre las 8:00 y las 11:00.

Encuesta de la Semana de premios de C-16 en CS-PEI (312 respuestas): «la pantalla se cerró mientras elegía el premio», 27 %; «la letra es muy pequeña», 22 %; «no supe si el premio quedó registrado», 18 %.

Funcionamiento de la v1: la tableta cierra la sesión a los 60 segundos sin actividad y guarda la sesión en el almacenamiento local para no pedirla de nuevo si la página se recarga. Si la consulta del saldo falla, muestra 0 puntos y deshabilita el botón Redimir. La API recalcula el saldo en cada consulta recorriendo todos los movimientos de la asesora desde su ingreso; registra un movimiento por cada producto facturado que da puntos, por cada redención y por cada vencimiento. Una asesora activa suma en promedio 28 movimientos por campaña; el año tiene 17 campañas. El gateway corta cada petición a los 8 segundos.

Movimientos de historia por asesora:

| Movimientos | Asesoras |
|---|---|
| Hasta 1.000 | 30.400 |
| 1.001 a 2.000 | 7.900 |
| 2.001 a 2.200 | 1.380 |
| 2.201 a 2.340 | 640 |
| 2.341 a 2.600 | 470 |
| Más de 2.600 | 210 |

Registros de la v1 del lunes 16 de noviembre de 2026 (tabletas «tab-pei-01» a «tab-pei-04», gateway «gw», API «api», base de datos «bd», tarea de vencimiento «tarea», reporte nocturno «reporte», mesa de soporte «soporte» y equipo de desarrollo «desarrollo»):

```text
00:40:11 reporte    INFO saldo nocturno fuera de línea AS-08817=4310 AS-09342=2875 AS-07760=6120
07:58:30 bd         METRICAS cpu=17% conexiones=11/80 consultas_lentas=0
08:02:14 tab-pei-03 INFO sesión iniciada asesora=AS-27741 version_app=2.3.0
08:02:14 api        INFO saldo asesora=AS-27741 movimientos=48 dur=203ms
08:02:14 gw         GET /v1/asesoras/AS-27741/puntos 200 dur=211ms
08:09:40 tab-pei-03 INFO sesión iniciada asesora=AS-08817
08:09:48 gw         GET /v1/asesoras/AS-08817/puntos 504 dur=8000ms limite_gateway=8000ms
08:09:48 tab-pei-03 INFO saldo mostrado=0; botón Redimir deshabilitado
08:09:48 api        INFO saldo asesora=AS-08817 movimientos=2412 dur=8241ms respuesta descartada: conexión cerrada por el gateway
08:15:02 tab-pei-04 INFO sesión iniciada asesora=AS-35520
08:15:03 api        INFO saldo asesora=AS-35520 movimientos=420 dur=1468ms
08:15:03 gw         GET /v1/asesoras/AS-35520/puntos 200 dur=1476ms
08:16:10 tab-pei-04 INFO redención registrada asesora=AS-35520 premio=PR-205 puntos=900
08:21:30 tab-pei-01 INFO sesión iniciada asesora=AS-09342
08:21:38 gw         GET /v1/asesoras/AS-09342/puntos 504 dur=8000ms limite_gateway=8000ms
08:21:38 tab-pei-01 INFO saldo mostrado=0; botón Redimir deshabilitado
08:21:38 api        INFO saldo asesora=AS-09342 movimientos=2388 dur=8159ms respuesta descartada: conexión cerrada por el gateway
08:30:00 api        METRICAS cpu=29% mem=41% p95_get_saldo=1910ms errores_5xx=0
08:33:12 tab-pei-02 INFO sesión iniciada asesora=AS-07760
08:33:20 gw         GET /v1/asesoras/AS-07760/puntos 504 dur=8000ms limite_gateway=8000ms
08:33:20 tab-pei-02 INFO saldo mostrado=0; botón Redimir deshabilitado
08:33:21 api        INFO saldo asesora=AS-07760 movimientos=2651 dur=9053ms respuesta descartada: conexión cerrada por el gateway
08:40:05 tab-pei-02 INFO diagnóstico de red latencia_gw=38ms paquetes_perdidos=0%
08:47:44 api        INFO saldo asesora=AS-30117 movimientos=2290 dur=7826ms
08:47:44 gw         GET /v1/asesoras/AS-30117/puntos 200 dur=7834ms
09:02:10 soporte    RECLAMO CS-PEI: AS-08817, AS-09342 y AS-07760 dicen que les borraron los puntos
09:05:33 soporte    HIPOTESIS: la tarea de vencimiento del cierre de C-16 borró puntos de más
09:10:12 tarea      CONSULTA puntos vencidos al cierre de C-16: AS-08817=0 AS-09342=0 AS-07760=0
09:12:50 desarrollo PROPUESTA subir limite_gateway a 30000ms
09:14:03 bd         METRICAS cpu=21% conexiones=14/80 consultas_lentas=0
```

### 4.2 Contrato de API o sistema bajo prueba

Cada petición lleva el token de sesión (Authorization: Bearer). El token identifica al usuario, su rol (ASESORA o AUXILIAR_CENTRO) y el centro de la tableta. Solo existen estos dos endpoints. El calendario, los premios con sus existencias, las asesoras, los lotes y las redenciones anteriores se cargan como datos iniciales.

```text
GET /api/v1/asesoras/{codigo}/puntos
  ASESORA: solo su propio código. AUXILIAR_CENTRO: asesoras de su centro.
  Otro código: 404 (misma respuesta si no existe).
200: {
  "asesora": "AS-10233",
  "disponible": ...,
  "en_transito": [ { "lote": "L-4", "puntos": ..., "disponible_desde": "..." } ],
  "por_vencer": [ { "lote": "L-2", "puntos": ..., "vence": "..." } ],   puntos que quedan, por fecha
  "redenciones_recientes": [ Redencion ],                             máximo 10
  "calculado_en": "2026-11-19T08:14:00-05:00"
}

POST /api/v1/redenciones                                          solo ASESORA
Cabecera Idempotency-Key: UUID, obligatoria. La misma clave con el mismo cuerpo devuelve
la respuesta original sin registrar otra redención.
Cuerpo:
{
  "premio": "PR-205",      premio del catálogo de la campaña vigente en el centro de la sesión
  "cantidad": 2            entero de 1 a 3
}
201: Redencion
400: { "errores": [ { "campo": "cantidad", "mensaje": "..." } ] }
403: el rol no puede redimir
409: { "codigo": "SALDO_INSUFICIENTE" | "SIN_EXISTENCIAS" | "ASESORA_INACTIVA", "mensaje": "..." }

Redencion:
{
  "id": "...",
  "asesora": "AS-10233",
  "centro": "CS-PEI",
  "premio": "PR-205",
  "cantidad": 2,
  "puntos": ...,
  "consumos": [ { "lote": "...", "puntos": ..., "vence": "..." } ],
  "saldo_disponible": ...,
  "fecha_hora": "..."
}
```

### 4.3 Glosario del dominio

- Asesora: vendedora independiente que compra productos a la empresa y los revende. Se identifica con un código AS-NNNNN y pertenece a un centro de servicio.
- Auxiliar del centro: empleado del centro que consulta el saldo de las asesoras de su centro para orientarlas (rol AUXILIAR_CENTRO). No redime.
- Campaña: periodo de tres semanas, del lunes a las 00:00 al domingo de la tercera semana a las 23:59, hora de Colombia, según el calendario de 4.1.
- Asesora activa: la que tiene pedido facturado en al menos una de las dos últimas campañas cerradas en el momento de la redención. Solo las asesoras activas redimen.
- Lote de puntos: puntos que la asesora recibe cuando paga el pedido de una campaña (su campaña de origen). El lote se puede redimir 48 horas después de su abono, que es el plazo para reversar pagos; antes, sus puntos están en tránsito.
- Vencimiento: los puntos que queden de un lote vencen al cierre de la sexta campaña después de su campaña de origen. Un lote de C-10 de 2026 vence al cierre de C-16 de 2026.
- Saldo disponible: puntos que quedan en los lotes que ya se pueden redimir y no han vencido.
- Redención: cambio de puntos por unidades de un premio en un centro. Consume los puntos disponibles empezando por el lote que vence primero y descuenta las existencias del premio en ese centro. Una redención registrada no se anula ni se modifica.
- Existencias: unidades de un premio disponibles en un centro.
- Semana de premios: segunda semana de cada campaña, cuando las asesoras recogen premios en los centros.
- Clave de idempotencia: identificador que la tableta asigna a cada redención; si la misma solicitud llega dos veces con la misma clave, se registra una sola redención.
- Movimiento: en la v1, registro histórico de un abono de puntos por producto, de una redención o de un vencimiento.


## 5. Lo que debes resolver

### 5.1 Parte 1: Corte vertical: API y persistencia (30 min)

Construir desde cero los 2 endpoints y las 2 entidades descritos, con sus reglas de negocio y pruebas.

La API muestra el saldo de una asesora y registra redenciones con los datos de 4.1, consumiendo puntos de sus lotes y existencias del centro. Las pruebas cubren las siete solicitudes del 19 de noviembre, en orden, y sus bordes.

Entregables de esta parte: código del servidor, pruebas del servidor, README.md.

### 5.2 Parte 2: Corte vertical: interfaz (25 min)

Construir la pantalla y el formulario que consumen tu API, con validación coherente en cliente y servidor, accesibilidad WCAG 2.2 AA y protección de los datos sensibles en ambas capas.

Pantalla de la tableta. Para la asesora de la sesión: arriba, su saldo (disponible, en tránsito con la fecha en que podrá usarlo y por vencer con su fecha); debajo, el formulario para redimir (premio y cantidad) con el total de puntos. Al registrar, muestra los puntos usados, el saldo restante y el número de redención. El auxiliar solo consulta saldos por código. Si el envío falla, no queda una redención doble. Los errores dicen qué corregir.

Entregables de esta parte: código del cliente, pruebas del cliente.

### 5.3 Parte 3: Incidente, riesgos y extensión (20 min)

Analizar el incidente descrito, que cruza cliente y servidor, registrar los riesgos técnicos y dejar una guía para que un desarrollador junior extienda el corte.

El 16 de noviembre, en CS-PEI, AS-08817, AS-09342 y AS-07760 vieron 0 puntos y no pudieron redimir. Soporte cree que la tarea de vencimiento del cierre de C-16 borró puntos de más; infraestructura, que la red del centro es lenta; desarrollo propone subir a 30 segundos el límite del gateway, y la coordinadora dice que a la mayoría sí les funcionó. Registros en 4.1.

INCIDENTE.md: hipótesis, evidencia que descarta cada una, causa raíz, capa y cómo tu corte evita repetirla. RIESGOS.md: riesgos técnicos con probabilidad, impacto y mitigación. Desde C-18 cada premio tendrá un máximo de unidades por asesora en la campaña: GUIA-EXTENSION.md debe permitir que un desarrollador nuevo lo agregue sin ayuda en ambas capas.

Entregables de esta parte: INCIDENTE.md, RIESGOS.md, GUIA-EXTENSION.md.


## 6. Requisitos no funcionales y restricciones

- Rendimiento: GET con p95 ≤ 300 ms para asesoras con 3.000 movimientos de historia; POST con p95 ≤ 500 ms y 40 tabletas concurrentes.
- Consistencia: dos redenciones simultáneas no pueden gastar los mismos puntos ni la misma unidad de premio; la clave de idempotencia vale 24 horas.
- Trazabilidad: cada redención conserva de qué lotes tomó los puntos.
- Tableta compartida: por política de seguridad, la sesión se cierra tras 60 segundos sin actividad; al cerrarse no queda en la tableta ningún dato de la asesora (memoria, almacenamiento, caché ni historial).
- Ley 1581 de 2012: el saldo y las redenciones de una asesora solo los ven ella y el auxiliar de su centro.
- Acceso: sesión simulada (en DECISIONES.md, cómo entraría la identidad corporativa).
- Cliente: tableta Android de 10 pulgadas con Chrome; auxiliares con Edge y Firefox. WCAG 2.2 AA.
- Tecnología: aprobada por IAS, ejecutable localmente.

## 7. Verificación y calidad

Tu entrega debe incluir pruebas automatizadas que se ejecuten con un solo comando documentado en el README, y al menos una verificación no funcional: una medición de rendimiento del endpoint más exigido y una revisión automática de accesibilidad de la pantalla. Indica en DECISIONES.md qué probaste, qué no y por qué.

## 8. Registro de decisiones

DECISIONES.md es obligatorio y se evalúa tanto como la solución. Registra cada decisión que tomes, no solo las grandes: tecnología, arquitectura, patrones, diseño, datos, seguridad, rendimiento, pruebas y lo que decidiste no hacer. Para cada una explica qué alternativas consideraste y por qué elegiste la tuya en este contexto. En la sustentación tendrás que defender cada decisión registrada.

```markdown
# Registro de decisiones — DS-FS-20261119-ohe7
Inicio: <hora> · Fin de la Parte 1: <hora> · Fin: <hora>

## Supuestos
| # | Supuesto | Por qué lo asumí | Qué cambiaría si es falso |
|---|---|---|---|

## Decisiones
### D-01 <Título corto>
- **Tema:** stack | arquitectura | patrón | diseño | datos | seguridad | rendimiento | pruebas | operación | proceso | otro
- **Contexto:** qué problema o restricción obliga a decidir.
- **Alternativas consideradas:** al menos dos, con pros y contras en este contexto.
- **Decisión:** qué elegí.
- **Por qué:** la razón determinante, con datos del enunciado si aplica.
- **Consecuencias y trade-offs:** qué gano, qué sacrifico, qué deuda acepto.
- **Dónde se ve:** archivo, componente, commit o artefacto.

(Una entrada por cada decisión: no solo las grandes. Incluye lo que decidiste no hacer.)

## Lo que dejé fuera y por qué

## Si tuviera más tiempo
```

## 9. Uso de IA

Puedes usar asistentes de IA durante la prueba. No necesitas entregar tus conversaciones con la IA.
Ten presente que la evaluación no termina con la entrega. En una sustentación de 30 minutos, sin asistencia de IA, tendrás que:
- explicar tu solución de memoria y recorrerla sin ayuda;
- defender cada decisión de DECISIONES.md y las alternativas que descartaste;
- adaptar tu solución en vivo a un cambio que se te planteará;
- responder por cualquier parte de lo que entregaste.

Lo que no puedas explicar o defender en la sustentación no cuenta como evidencia, aunque esté en la entrega. Usa la IA como apoyo, pero toma tú cada decisión y asegúrate de entender todo lo que entregas.

## 10. Criterio de completitud

Tu prueba está completa cuando se cumple todo lo siguiente:
- Parte 1: Los endpoints responden según las reglas de negocio y sus pruebas pasan con un solo comando.
- Parte 2: La pantalla y el formulario funcionan contra tu API, la validación es coherente en ambas capas y las pruebas pasan.
- Parte 3: INCIDENTE.md ubica la causa raíz en la capa correcta con evidencia y GUIA-EXTENSION.md permite extender el corte sin ayuda.
- DECISIONES.md registra cada decisión con sus alternativas y las tres horas.

Una parte incompleta se evalúa por lo que muestra; lo que no alcanzaste a hacer se explorará en la sustentación.

## 11. Entrega

Entrega un repositorio Git con commits pequeños y descriptivos (la historia de commits se revisa) y un README con los comandos para instalar, ejecutar y probar.

Archivos obligatorios:
- `README.md`
- `DECISIONES.md`
- `INCIDENTE.md`
- `RIESGOS.md`
- `GUIA-EXTENSION.md`
