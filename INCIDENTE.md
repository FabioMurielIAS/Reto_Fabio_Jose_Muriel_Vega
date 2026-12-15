# Incidente del 16 de noviembre de 2026: "0 puntos" en CS-PEI

**Resumen:** AS-08817, AS-09342 y AS-07760 vieron 0 puntos y no pudieron redimir. Sus puntos nunca se borraron:

- La **API** tarda más de 8 s en calcular su saldo, porque recorre toda su historia de movimientos.
- El **gateway** corta la petición a los 8 s y responde 504.
- La **tableta** convierte ese error en "0 puntos" y deshabilita Redimir.

**Causa raíz:** capa de API (servidor). El algoritmo de saldo tiene un costo lineal en la historia de la asesora.
**Agravante:** capa de cliente. La tableta presenta un error como si fuera un dato.

## 1. Línea de tiempo (registros de la v1)

| Hora | Fuente | Hecho |
|---|---|---|
| 00:40 | reporte | El saldo nocturno de las tres asesoras es positivo: AS-08817 = 4.310, AS-09342 = 2.875, AS-07760 = 6.120. |
| 07:58 | bd | CPU al 17 %, 11/80 conexiones, 0 consultas lentas. |
| 08:02 | tab-pei-03 | AS-27741 (48 movimientos): saldo en 203 ms, respuesta 200. |
| 08:09:48 | gw / api / tab-pei-03 | AS-08817 (**2.412 movimientos**): la API tarda **8.241 ms**, el gateway corta a **8.000 ms** (504) y la tableta muestra "saldo 0, Redimir deshabilitado". |
| 08:15 | tab-pei-04 | AS-35520 (420 movimientos): 1.468 ms, respuesta 200, redime con normalidad. |
| 08:21:38 | gw / api / tab-pei-01 | AS-09342 (**2.388**): **8.159 ms**, 504, "saldo 0". |
| 08:30 | api | p95 del GET de saldo = **1.910 ms**, `errores_5xx=0`. |
| 08:33:20 | gw / api / tab-pei-02 | AS-07760 (**2.651**): **9.053 ms**, 504, "saldo 0". |
| 08:40 | tab-pei-02 | Diagnóstico de red: latencia de 38 ms y 0 % de pérdida. |
| 08:47 | api / gw | AS-30117 (**2.290**): **7.826 ms**, respuesta 200 (pasó con 174 ms de margen). |
| 09:02–09:12 | soporte / tarea / desarrollo | Reclamo, hipótesis de vencimiento, consulta a la tarea (0 vencidos) y propuesta de subir el límite a 30 s. |
| 09:14 | bd | CPU al 21 %, 14/80 conexiones, 0 consultas lentas. |

## 2. Hipótesis y evidencia

### H1 (soporte): "La tarea de vencimiento del cierre de C-16 borró puntos de más". **Descartada.**
- La propia tarea reporta **0 puntos vencidos** al cierre de C-16 para las tres asesoras (09:10).
- El reporte nocturno de ese mismo día (00:40) muestra saldos positivos de 4.310, 2.875 y 6.120.
- El "0" aparece en la tableta **en el mismo segundo** en que el gateway responde 504 (08:09:48, 08:21:38 y 08:33:20). Es la reacción del cliente a un error, no un saldo calculado.
- La API sí calculó el saldo, pero su respuesta se descartó: "respuesta descartada: conexión cerrada por el gateway".

### H2 (infraestructura): "La red del centro es lenta". **Descartada.**
- El diagnóstico de tab-pei-02 da 38 ms de latencia y 0 % de pérdida.
- La misma tableta tab-pei-03 resolvió a AS-27741 en 211 ms siete minutos antes de fallar con AS-08817. La red es la misma; la asesora es distinta.
- El tiempo se pasa **dentro de la API**: la API registra 8.241, 8.159 y 9.053 ms de su lado. El gateway solo mide su propio límite (8.000 ms).

### H3 (implícita): "La base de datos está saturada". **Descartada.**
- CPU de la base al 17 y 21 %, 11 a 14 de 80 conexiones y `consultas_lentas=0` antes y después del incidente.
- El costo está en el cálculo que hace la API sobre los movimientos, no en una consulta lenta.

### H4 (desarrollo): "Subir el límite del gateway a 30 s". **No corrige la causa.**
- Haría pasar a estas tres asesoras (9 s < 30 s), pero el costo sigue creciendo unos 28 movimientos por campaña. El problema vuelve, solo que más tarde y con esperas más largas.
- Con el p95 ya en 1.910 ms (el objetivo es 300 ms) y filas de hasta 40 asesoras frente a 4 tabletas, esperas de 9 a 30 s por consulta alargan la fila. Esto con una población que en un 38 % tiene más de 55 años, que lee con calma y que tiene una sesión que se cierra a los 60 s.
- Las peticiones largas retienen hilos y conexiones de la API justo en el pico (60 % de 9.000 redenciones entre las 8:00 y las 11:00).
- A lo sumo sirve como **mitigación temporal**, junto con la corrección real.

### H5 (coordinadora): "A la mayoría sí les funcionó". **Cierto, y confirma la causa raíz.**
- El fallo no es aleatorio: es **determinista según el tamaño de la historia**. La duración es lineal, a unos 3,42 ms por movimiento:

| Asesora | Movimientos | Duración en la API | ms/mov |
|---|---|---|---|
| AS-35520 | 420 | 1.468 | 3,50 |
| AS-30117 | 2.290 | 7.826 | 3,42 |
| AS-09342 | 2.388 | 8.159 | 3,42 |
| AS-08817 | 2.412 | 8.241 | 3,42 |
| AS-07760 | 2.651 | 9.053 | 3,41 |

- Límite: 8.000 ms / 3,42 ms ≈ **2.340 movimientos**, que es exactamente la frontera de la tabla del enunciado. Hoy fallan siempre **680 asesoras** (470 + 210, el 1,7 %), las más antiguas y fieles. Otras **640** (de 2.201 a 2.340) están al borde, como AS-30117, y fallan con cualquier variación de carga.
- La situación empeora cada campaña. Una asesora activa suma unos 28 movimientos por campaña, unos 476 al año (17 campañas). El grupo de 1.001 a 2.000 (7.900 asesoras) cruzará el límite en uno a tres años.

## 3. Causa raíz y capa

**Capa de API (servidor), en el algoritmo de cálculo del saldo.** La v1 recalcula el saldo en cada consulta recorriendo **todos** los movimientos de la asesora desde su ingreso (abonos por producto, redenciones y vencimientos). El costo es O(n) sobre una historia que solo crece. Para unas 2.340 asesoras ese costo cruza el corte de 8 s del gateway.

Factores contribuyentes:

1. **Cliente (tableta):** ante un error muestra "0 puntos" y deshabilita Redimir. Convierte un error técnico en un dato falso que la asesora lee como "me borraron los puntos". Eso desvió el diagnóstico hacia la tarea de vencimiento.
2. **Observabilidad:** la API reportó `errores_5xx=0` en el mismo periodo, porque el 504 lo genera el gateway y la API no registró que su respuesta se había descartado. El problema solo se vio por el reclamo.
3. **Sin objetivo de latencia vigilado:** un p95 de 1.910 ms frente a un objetivo de 300 ms no generó ninguna alerta.

## 4. Cómo lo evita este corte

| Causa | En la v1 | En este corte | Evidencia |
|---|---|---|---|
| Saldo O(historia) | Recorre todos los movimientos | **Estado materializado por lote** (`lote.restante`). El GET lee solo los lotes con puntos que no vencieron (≤ 7 por la regla de vencimiento, con índice `(asesora, vence)`) y las 10 redenciones recientes. El costo no depende de la historia. | `ConsultarSaldoEndpoint.cs`, D-19 |
| Latencia sin control | p95 de 1.910 ms | GET con 3.000 movimientos: **p95 ≈ 8 ms** (objetivo 300 ms), medido en una **prueba automática que falla** si alguien vuelve a recorrer la historia | `RendimientoTests.cs`, D-34 |
| Dependencia de una tarea batch de vencimiento | Tarea al cierre | El vencimiento **se evalúa al leer** contra "ahora", sin una tarea que pueda fallar o atrasarse | `ReglasLote.Estado`, D-20 |
| Cliente que muestra 0 ante un error | "saldo mostrado=0" | Requisito para la Parte 2: ante un error, mensaje explícito ("No pudimos consultar tu saldo. Tus puntos están a salvo.") y botón Reintentar. **Nunca un número inventado.** | Parte 2 / GUIA-EXTENSION |
| Un 5xx invisible | `errores_5xx=0` | Logs con ruta, estado y duración, sin datos personales. En RIESGOS se recomienda alertar sobre el p95 y sobre la tasa de 504 en el gateway, y propagar un id de petición entre gateway y API. | RIESGOS.md R-05 |

## 5. Acciones recomendadas para la v1 mientras se reemplaza

1. **Inmediata:** corregir el cliente para que un error no se muestre como 0, y dar un camino alternativo: el auxiliar consulta el saldo por la línea telefónica.
2. **Temporal:** subir el límite del gateway solo para este endpoint, mientras se despliega la corrección. Con fecha de retiro.
3. **Definitiva:** migrar al saldo materializado de este corte, empezando por CS-PEI. Conciliar contra el reporte nocturno los primeros días.
