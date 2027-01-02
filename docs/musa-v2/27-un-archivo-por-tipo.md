# Nueva intención · Cada tipo en su archivo

[← Musa v2](README.md) · [Decisiones](04-decisiones.md) · Plan FDE v8

**Estado:** estación 1 y decisiones de la estación 4 **firmadas por Cristian Sifuentes el 02/01/2027**. Construida y verificada el mismo día en `features/un-archivo-por-tipo`. [Resultado](#resultado) aceptado por él el mismo día.

## Estación 1 · Intención

**La petición, en palabras del cliente:** «sacar todo el código que se pueda ir a archivos independientes, para tener una mejor organización».

**Hipótesis verificable:** si cada clase vive en un archivo con su nombre, se encuentra por el nombre del archivo, sin buscar dentro de otros, y Musa se comporta exactamente igual.

| | |
|---|---|
| Para qué | Encontrar y leer el código más rápido |
| Quién decide | Cristian Sifuentes |
| Qué **no** resuelve | Ningún fallo. No hace a Musa más rápida ni más segura |

### Cómo se sabrá que salió bien

1. Los archivos con más de un tipo bajan de **69** a solo las excepciones que se firmen.
2. La lista de tipos compilados, con su nombre completo, es **idéntica** antes y después.
3. Pasan todas las pruebas de hoy, sin modificarlas.
4. La solución compila sin errores ni avisos nuevos.

### Qué no es

- No cambia rutas, mensajes, tablas, reglas ni textos.
- No renombra clases ni espacios de nombres.
- No toca las aplicaciones de Angular.

**Firmado por Cristian Sifuentes, 02/01/2027.** El cómo no se decide aquí: es la estación 4.

## Estación 2 · Cómo está hoy

Medido el 02/01/2027 sobre los 186 archivos `.cs` del repositorio (11 003 líneas, 368 tipos sin contar los anidados):

| Grupo | Archivos con varios tipos | Tipos dentro | Archivos nuevos si va uno por tipo |
|---|---|---|---|
| **Sales, Catalog, Customers y la tienda** | 20 | 116 | 96 |
| Contratos (`src/Contracts`) | 4 | 34 | 30 |
| Products, Orders, Subscriptions y Emails (del curso) | 18 | 51 | 33 |
| Librerías compartidas (`src/Shared`) | 25 | 59 | 34 |
| Pruebas y herramientas | 2 | 4 | 2 |
| **Total** | **69** | **264** | **195** |

Además, tres `Program.cs` (Sales, Catalog y Customers) tienen dentro una clase de salud.

### Los más cargados

| Archivo | Líneas | Tipos | Qué mezcla |
|---|---|---|---|
| `Sales/Pedidos.cs` | 398 | 12 | Respuestas, cliente HTTP de Catalog, crear, cambiar estado, tres consumidores y las rutas |
| `Catalog.Api.Write/Reservas.cs` | 302 | 9 | Opciones, servicio de reservas, movimiento de stock, barrido, consumidor y rutas |
| `Customers/Customers/Customers.cs` | 255 | 10 | Base de datos, entidades, copia de países, reglas y rutas |
| `Sales/Domain/Pedido.cs` | 217 | 16 | Datos, estados, reglas, tarjetas, eventos y el agregado `Order` |
| `Customers/Organization/Organization.cs` | 209 | 9 | Base de datos, entidades, reglas y rutas |

### Dos niveles distintos de trabajo

| | Nivel 1 · Mover | Nivel 2 · Extraer |
|---|---|---|
| Qué es | Cortar una clase y pegarla en su archivo | Partir una clase o un método en piezas nuevas |
| ¿Cambia el código? | No | Sí, aunque haga lo mismo |
| Riesgo | Bajo | Medio: toca vender y apartar stock |

Lo que se encontró para el nivel 2:

| Dónde | Qué se puede extraer |
|---|---|
| `PedidosEndpoints` | La consulta de la lista de pedidos, con todos sus filtros, está escrita dentro de la ruta |
| `ServicioDePedidos` | Además de crear el pedido, revisa las copias locales y pide números a las secuencias |
| `Escrituras.cs` | Productos y categorías en la misma clase |
| `Program.cs` de Sales y de Catalog | Rutas de lectura escritas en el arranque |
| `BaseDeVentas`, `BaseDelCatalogo`, `BaseViva<T>` | Tres revisiones de salud que hacen lo mismo; `BaseViva<T>` ya sirve para cualquier base |
| `Clave<T>()` | La clave de un evento se calcula igual en Sales, Catalog y Customers |

## Estación 3 · Qué puede salir mal

| Riesgo | Por qué | Cómo se evita |
|---|---|---|
| **Dejar mensajes sin leer** | El nombre completo de la clase, con su espacio de nombres, se guarda en RabbitMQ y en el outbox (`OutboxMessage.cs:35`, `RabbitMQMessagePublisher.cs:99`) | No se cambia ningún espacio de nombres; lo comprueba el criterio 2 |
| Carpetas que no coinciden con el espacio de nombres | Es la consecuencia de lo anterior: Rider y VS Code lo sugieren como aviso | Se acepta, y se escribe por qué |
| Perder comentarios | Algunos describen el archivo entero, no una clase | Se mueven con la clase principal |
| Referencias antiguas | Otros documentos citan líneas, como `Pedidos.cs:46` | Se dejan: cuentan cómo era ese día |
| Perder el rastro en Git | Partir un archivo dificulta ver su historia | Un commit por archivo partido, sin otros cambios |
| Demasiados archivos pequeños | 195 más, muchos de una sola línea | Se deciden excepciones en la estación 4 |

Ningún script de `tools`, ni el CI, depende del nombre de estos archivos.

## Estación 4 · Decisiones

| # | Pregunta | Decisión |
|---|---|---|
| 1 | ¿Nivel 1, nivel 2 o los dos? | **Nivel 1 primero y completo.** El nivel 2, después y aparte |
| 2 | ¿Qué partes de Musa? | **Empezar por Sales, Catalog, Customers y la tienda**: ahí está la mezcla |
| 3 | ¿Los contratos, uno por archivo? | **No.** Son registros de una línea, y juntos se leen como el catálogo de mensajes |
| 4 | ¿Una interfaz y su única clase, separadas? | **Sí**, si se llega a la parte del curso |
| 5 | ¿Tipos anidados y versiones genéricas del mismo nombre? | **Se quedan**: pertenecen a su clase |

**Firmadas las cinco por Cristian Sifuentes, 02/01/2027.** El código del curso y `src/Shared` quedan para una segunda vuelta. **Se revisa cuando** se decida hacerla, o cuando un contrato deje de ser un registro corto.

### Cómo quedaría Sales

```text
Musa.Services.Sales/
├── Program.cs
├── SalesDb.cs
├── Domain/       Order · Linea · NuevoPedido · Estado · ReglasDePedido · Tarjetas · IdDePedido · Events/…
├── Pedidos/      ServicioDePedidos · CambiosDeEstado · ClienteDeCatalogo · PedidosEndpoints · PedidoRespuesta…
├── Consumers/    ProyeccionDePedidos · ProyeccionDeEstados · PerdidaDeReserva
├── Copias/       CopiaDeClientes · CopiaDeOrganizacion · CopiaDeProductos…
├── Data/         PedidoFila · LineaFila · ClaveDeIdempotencia
└── Health/       BaseDeVentas
```

## Resultado

Medido el 02/01/2027. Un commit por archivo partido, y uno final que quita los `using` sobrantes.

| Criterio | Antes | Después |
|---|---|---|
| Archivos con varios tipos en Sales, Catalog, Customers y la tienda | 20 | **0** |
| Archivos con varios tipos en todo el repositorio | 69 | 49: los 4 de contratos (decisión 3) y 45 de la segunda vuelta |
| Tipos compilados de los cinco proyectos, con sus miembros | 136 | 136, **lista idéntica** |
| Pruebas | 337 de 337 | 337 de 337, sin modificar ninguna |
| Compilación | 0 errores, 1 aviso | 0 errores, el mismo aviso |
| Verificación completa (`verificar.sh`) | No se midió antes | 9 de 9 en verde, con 101 flujos y 89 ejercicios |

- El repositorio pasa de 186 a **285 archivos `.cs`**: 99 más.
- De Sales, Catalog, Customers y la tienda, el archivo más largo era `Pedidos.cs`, con 398 líneas. Ahora es `Escrituras.cs`, con 205, que ya tenía un solo tipo: partirlo es del nivel 2.
- Con cada archivo partido se comprobó que las líneas de código eran las mismas, que compilaba y que sus pruebas sin servicios pasaban. Las que necesitan a Musa encendida se corrieron al principio y al final.
- `Seguimiento.cs` ya tenía un solo tipo; se movió a la carpeta `Tienda/Seguimiento` con los otros dos del seguimiento.
