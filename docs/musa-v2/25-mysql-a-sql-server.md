# Nueva intención · SQL Server en lugar de MySQL

[← Musa v2](README.md) · [Decisiones](04-decisiones.md) · Plan FDE v8, estación 1

**Estado:** estación 1 **propuesta** el 31/12/2026, pendiente de firma. No se ha tocado código ni datos.

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Vamos a sustituir MySQL por SQL Server. Queremos que lo que usa MySQL ahora use SQL Server.» MongoDB **no** se retira: lo decidió el mismo día.

**Hipótesis verificable:** lo que hoy se guarda en MySQL se guarda en SQL Server, MySQL deja de existir en Musa y todo lo demás funciona igual.

| | |
|---|---|
| Para qué | Una base menos que mantener, encender y respaldar |
| Quién decide | Cristian Sifuentes |
| A quién le sirve | A quien mantiene Musa. **Quien compra u opera no debe notar nada** |
| Dolor | MySQL está encendido para un solo servicio, y al arrancar necesita un arreglo propio en `levantar.sh` |

### Qué usa MySQL hoy

Medido el 31/12/2026 en el código y en la base de esta Mac.

| Qué | Detalle |
|---|---|
| Servicio | **Uno solo:** `Products.Api.Write`, que crea y edita los productos del catálogo original |
| Tabla `Products` | 38 filas, con ids del 1 al 38: nombre y descripción |
| Tabla `Outbox` | 64 mensajes, todos ya enviados |
| Quién más lo consulta | Tres guiones: `levantar.sh`, `caos.sh` y `carga.sh` |
| Memoria | 101 MiB en reposo |

La tienda y Musa Web no pasan por aquí: usan el servicio `Catalog`, que ya está en SQL Server.

### Criterio de éxito

1. **Nada usa MySQL:** ni código, ni paquetes, ni contenedor, ni guiones. Una comprobación falla si vuelve.
2. **Los productos que haya el día del traslado se conservan**, con el mismo id, nombre y descripción, comparados uno por uno. MongoDB los busca por ese id.
3. **Crear y editar un producto funciona igual**, con las mismas rutas y respuestas: `flujos.sh` pasa sin cambiar lo que comprueba.
4. **Ningún mensaje se pierde ni se duplica** al apagar RabbitMQ: `caos.sh` da 0 y 0.
5. **Una instalación desde cero arranca** con `levantar.sh`, sin MySQL.
6. **El núcleo usa menos memoria que hoy**, medido antes y después con `memoria.sh`.

### Qué no es

- **No retira MongoDB.** Sigue guardando la historia de los pedidos y la vista de estos productos.
- **No retira los servicios antiguos** `Products` y `Orders`. Esa es la D24, que sigue sin firmar.
- No une este catálogo con el de la tienda: siguen siendo dos.
- No cambia rutas, mensajes, reglas ni pantallas.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| **`musa_catalog` ya tiene tablas `Products` y `Outbox`**, que son de la tienda. Mezclarlas la dañaría | Estación 4: decidir dónde viven las nuevas |
| Que los ids cambien al trasladarlos y MongoDB muestre otro producto | Estación 6: se conservan, y el siguiente producto recibe el número que toca |
| La conexión a SQL Server reintenta sola, y así no admite las transacciones como están escritas en este servicio | Estación 4: adaptar crear y editar para que el producto y su mensaje se sigan guardando juntos |
| Textos con acentos o emojis | Estación 4: columnas que los admitan, y compararlos |
| Perder datos al apagar MySQL | Estación 6: copia de seguridad y comparación antes de quitar el contenedor |

**Firma:** pendiente. El cómo no se decide aquí: es la estación 4.
