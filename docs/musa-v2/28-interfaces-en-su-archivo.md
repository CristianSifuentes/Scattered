# Nueva intención · Cada interfaz en su archivo

[← Musa v2](README.md) · [Un archivo por tipo](27-un-archivo-por-tipo.md) · Plan FDE v8

**Estado:** estaciones 1 y 4 **firmadas por Cristian Sifuentes el 02/01/2027**, con un cambio suyo en la decisión 1. Construida y verificada el mismo día en `features/interfaces`. [Resultado](#resultado) aceptado por él el mismo día.

## Estación 1 · Intención

**La petición, en palabras del cliente:** «analiza las interfaces, hay código de interfaces que podamos separar o llevar a archivos».

**Hipótesis verificable:** si cada interfaz vive en un archivo con su nombre, se ve qué **promete** una pieza sin leer cómo lo hace, y Musa se comporta exactamente igual.

| | |
|---|---|
| Para qué | Encontrar y leer los contratos internos del código |
| Quién decide | Cristian Sifuentes |
| Qué **no** resuelve | Ningún fallo |
| De dónde viene | La decisión 4 de [la intención 27](27-un-archivo-por-tipo.md): una interfaz y su clase se separan. Quedó para la segunda vuelta |

### Cómo se sabrá que salió bien

1. Ninguna interfaz comparte archivo con una clase u otra interfaz de **distinto nombre**, salvo las excepciones firmadas.
2. La lista de tipos compilados, con su nombre completo, es **idéntica** antes y después.
3. Pasan las 337 pruebas de hoy, sin modificarlas, y la verificación completa.
4. Compila sin errores ni avisos nuevos.

### Qué no es

- No crea ni borra interfaces.
- No cambia nombres, espacios de nombres ni lo que se registra al arrancar.
- No toca las interfaces de TypeScript de las aplicaciones de Angular.

**Firmado por Cristian Sifuentes, 02/01/2027.**

## Estación 2 · Cómo está hoy

Medido el 02/01/2027: **44 declaraciones de interfaz**, con 40 nombres distintos.

| Situación | Declaraciones | Archivos |
|---|---|---|
| Ya en su archivo | 8 | 7 |
| **Mezcladas con una clase** | **26** | 24 |
| **Varias interfaces distintas en un archivo** | **8** | 2 |
| Anidada o de una prueba | 2 | 2 |

Las mezcladas:

| Dónde | Interfaces |
|---|---|
| Orders (8) | `IOrderRepository`, `ICreateOrderService`, `IGetOrderService`, `IOrderPaidService`, `IOrderDispatchedService`, `IOrderDeliveredService`, `IProductRepository`, `IProductNameService` |
| Products (6) | `IProductsReadStore`, `IProductsWriteStore`, `ICreateProductDetails`, `IUpdateProductDetails`, `IStockApi`, `IWarehouseApi` |
| Subscriptions (1) | `IDependenciaTest` |
| Librerías compartidas (11) | `IServiceDiscovery`, `ISecretManager`, `IAggregateRepository`, `IEventStore`, `IHandleMessage`, `IMessageHandlerRegistry`, `IInbox`, `IOutboxStore`, `IDomainMessagePublisher`, `IIntegrationMessagePublisher`, `IMongoDbConnectionProvider` |

Los dos archivos con varias: `IMessageHandler.cs` (tres nombres, cada uno con su versión genérica) e `IExternalMessagePublisher.cs` (dos nombres).

Sales, Catalog, Customers y la tienda no aparecen: quedaron ordenados en la intención 27.

### Lo que se encontró de paso

| Hallazgo | Detalle |
|---|---|
| **Una interfaz que nadie pide** | `IDomainMessagePublisher` se registra al arrancar, pero ninguna clase la recibe: esos mensajes salen hoy por el outbox |
| Interfaces de mentira | `IStockApi` e `IWarehouseApi` simulan servicios que no existen; `IDependenciaTest` es un ejemplo del curso |

No se borran aquí: quitar código es otra decisión.

## Estación 3 · Qué puede salir mal

| Riesgo | Cómo se evita |
|---|---|
| Cambiar el nombre completo de un tipo que viaja en RabbitMQ | No se toca ningún espacio de nombres; lo comprueba el criterio 2 |
| Romper a todos a la vez: `src/Shared` lo usan todos los servicios | Products, Orders y Subscriptions primero, y `Shared` al final. Se compila la solución entera en cada paso |
| Separar una explicación de su código | Los comentarios se mueven con su tipo |

## Estación 4 · Decisiones

| # | Pregunta | Decisión | Por qué |
|---|---|---|---|
| 1 | ¿Dónde va la interfaz? | **En una carpeta `Interface/`, dentro de la carpeta de su clase** | Lo decidió Cristian: las interfaces se ven agrupadas. Se había recomendado dejarlas junto a la clase |
| 2 | ¿La versión normal y la genérica del mismo nombre? | **Juntas**, como en la intención 27 | `IMessageHandler` e `IMessageHandler<T>` son la misma idea |
| 3 | ¿Y las otras clases que acompañan a esas interfaces? | **También a su archivo**: son 4 | `CreateProductResponse`, `ProductsDependencyFakeType`, `DiscoveryData` y `DependenciaTest`. Así esos archivos quedan terminados |

**Firmadas las tres por Cristian Sifuentes, 02/01/2027.** Las 8 que ya tenían su archivo también pasan a `Interface/`, para que haya una sola regla. Las carpetas no cambian el espacio de nombres. **Se revisa cuando** la carpeta estorbe más de lo que ordena.

Son **33 archivos nuevos**: 29 por las interfaces y 4 por esas clases.

```text
HOY                                DESPUÉS
Orders/Services/                   Orders/Services/
└── OrderPaidService.cs            ├── Interface/
    (interfaz + clase)             │   └── IOrderPaidService.cs   qué promete
                                   └── OrderPaidService.cs        cómo lo hace
```

## Resultado

Medido el 02/01/2027. Un commit por proyecto, y uno final que quita los `using` sobrantes.

| Criterio | Antes | Después |
|---|---|---|
| Interfaces que comparten archivo con otro tipo de distinto nombre | 34 declaraciones | **0**, salvo las 2 que se quedan (una anidada y una de prueba) |
| Archivos en carpetas `Interface/` | 0 | 38 |
| Archivos `.cs` del repositorio | 285 | 318: los 33 previstos |
| Tipos compilados de los 33 proyectos, con sus miembros | 372 | 372, **lista idéntica** |
| Pruebas | 337 de 337 | 337 de 337, sin modificar ninguna |
| Compilación | 0 errores, 1 aviso | 0 errores, el mismo aviso |
| Verificación completa (`verificar.sh`) | 9 de 9 | 9 de 9 en verde |
