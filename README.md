# Musa

![Musa](assets/musa-logo.svg)

**El backend de una tienda de arte en línea:** pedidos, catálogo, clientes y sucursales, en 14 servicios .NET 10 que se comunican por HTTP y RabbitMQ.

Es parte de **[Musa Platform](https://github.com/CristianSifuentes/musa-platform)**, junto con la tienda ([musa-online](https://github.com/CristianSifuentes/musa-online)) y el panel ([musa-web](https://github.com/CristianSifuentes/musa-web)).

| La compra aparece en el panel | Y se lleva hasta la entrega |
|---|---|
| ![El panel enseña la última obra comprada](assets/producto-panel.jpg) | ![El detalle de un pedido pagado, con su avance](assets/producto-pedido.jpg) |

## Arquitectura

```mermaid
flowchart LR
    apps["musa-online · musa-web"] --> gw["Gateway público<br/>:7283"]
    gw --> sales["Sales :60350"] & cw["Catalog.Api.Write :60330"] & cust["Customers :60340"]
    gw -->|"mirar la tienda"| cr["Catalog.Api.Read :60332"]
    sales -->|"aparta stock"| cw

    sales & cw & cust <-.->|"eventos"| bus{{RabbitMQ}}
    bus -.->|"fichas"| cr

    sales --- sql[("SQL Server<br/>una base por contexto")]
    cw & cust --- sql
    sales & cr --- mongo[("MongoDB")]
```

| Servicio | Qué hace | Datos |
|---|---|---|
| **Gateway público** :7283 | Única entrada de las aplicaciones. La tienda solo ve `/api/shop` | — |
| **Sales** :60350 | Pedidos: saga, event sourcing y estados | MongoDB y `musa_sales` |
| **Catalog.Api.Write** :60330 | Productos, categorías y reserva de stock | `musa_catalog` |
| **Catalog.Api.Read** :60332 | Lo que se ve en la tienda, al día por eventos | MongoDB |
| **Customers** :60340 | Clientes, países, sucursales y empleados | `musa_customers` y `musa_organization` |
| Gateway privado :7022 | Acceso interno con API key | — |
| Products (3), Orders (2), Subscriptions (2) y Emails | Vienen del curso y siguen vivos hasta retirarlos | MySQL y MongoDB |

Consul dice dónde está cada servicio y Vault guarda las credenciales. Módulos, límites y riesgos: **[ARCHITECTURE.md](ARCHITECTURE.md)**.

## Cómo ejecutar la aplicación

Hace falta Docker, el SDK de .NET y el runtime de ASP.NET Core 10.

| Qué | Comando |
|---|---|
| Levantar todo, desde cero o lo que falte | `tools/verificacion/levantar.sh` |
| Verificar que nada se rompió | `tools/verificacion/verificar.sh` |
| Probar caídas de RabbitMQ y de servicios | `tools/verificacion/caos.sh` |
| Detener los servicios | `tools/verificacion/detener.sh` |

Un pedido de punta a punta:

```bash
curl -k -X POST https://localhost:7283/api/sales/orders \
  -H 'Content-Type: application/json' -H 'Idempotency-Key: prueba-1' \
  -d '{"customerId":2,"branchId":1,"employeeId":1,"lines":[{"productId":1,"quantity":1}]}'
```

Cada servicio tiene Swagger en `/swagger`, y hay una [colección de Postman](tools/postman/README.md). Consul está en :8500, Vault en :8200 (`vault-musa-token`) y RabbitMQ en :15672 (`MusaAdmin` / `MusaPass`): credenciales solo para desarrollo.

## Qué está demostrado

| Pregunta | Respuesta medida |
|---|---|
| ¿Se puede vender dos veces la última pieza? | No: 20 intentos simultáneos, un solo comprador, las 20 veces |
| ¿Y si se corta internet al comprar? | Al reintentar se recibe el mismo pedido |
| ¿Y si cae RabbitMQ o un servicio? | 0 mensajes perdidos y 0 duplicados |
| ¿Puede un comprador ver los datos de otros? | No: 161 comprobaciones de la entrada |
| ¿Cómo se sabe que nada se rompió? | 101 flujos, 337 pruebas y 47 reglas con un comando, con [evidencia](tools/verificacion/evidencia/) |

**Falta:** usuarios y contraseñas, retirar los servicios del curso, y la [prueba con tres personas](docs/musa-v2/18-tienda-prueba.md).

## Estructura

| Carpeta | Contiene |
|---|---|
| `src/Api` | Los dos gateways |
| `src/Services` | Un servicio por contexto: un archivo por tipo, y las interfaces en `Interface/` |
| `src/Contracts` | Los mensajes que comparten los servicios, con versión |
| `src/Shared` | Lo común: arranque, mensajería, event sourcing, secretos y descubrimiento |
| `src/Tests` | Pruebas de servicios, contratos y librerías |
| `tools` | Levantar, verificar, operar y configurar la infraestructura |
| `docs/musa-v2` | **[Decisiones, contratos y resultados](docs/musa-v2/README.md)** |

Guías de las librerías: [mensajería](docs/communication/Readme.md) · [descubrimiento](docs/discovery/Readme.md) · [secretos](docs/secrets/Readme.md) · [verificación](tools/verificacion/README.md).

## De dónde viene

Musa nació como una copia de **[Distribt](https://github.com/ElectNewt/Distribt)**, el [curso de sistemas distribuidos](https://www.netmentor.es/curso/sistemas-distribuidos) de Ivan Abad (NetMentor), con licencia MIT. Después evolucionó hacia las 9 tablas de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep). Hasta el 30/12/2026 se llamó Scattered, y algunas guías conservan ese nombre.

<details>
<summary><b>Los capítulos del curso</b></summary>

<!-- progress:start (generado por tools/docs/progress.py desde docs/flow/chapters.json; no editar a mano) -->
Cada capítulo se replica en su propia rama `features/flowN` y tiene su guía en `docs/flow`. **17 de 17 capítulos** replicados.

- [x] 1 · [API Rest](https://www.netmentor.es/entrada/api-rest-csharp): esqueleto de microservicios creados con .NET · [guía](docs/flow/flow1.md)
- [x] 2 · [Patrón API Gateway](https://www.netmentor.es/entrada/patron-api-gateway) con YARP · [guía](docs/flow/flow2.md)
- [x] 3–4 · [Producers/Consumers](https://www.netmentor.es/entrada/patron-productor-consumidor) para la comunicación asíncrona [con RabbitMQ](https://www.netmentor.es/entrada/rabbitmq-comunicacion-asincrona) · [guía](docs/flow/flow3.md)
- [x] 5 · [Gestión de credenciales](https://www.netmentor.es/entrada/gestion-credenciales-vault) con Vault · [guía](docs/flow/flow4.md)
- [x] 6 · [Service discovery / registry](https://www.netmentor.es/entrada/service-registry-discovery-consul) con Consul · [guía](docs/flow/flow5.md)
- [x] 7 · [Sistema de logs](https://www.netmentor.es/entrada/servicio-logs-graylog) con Graylog y Serilog · [guía](docs/flow/flow6.md)
- [x] 8 · [CQRS](https://www.netmentor.es/entrada/patron-cqrs-explicado-10-minutos) para separar lecturas de escrituras · [guía](docs/flow/flow7.md)
- [x] 9 · [Event Sourcing](https://www.netmentor.es/entrada/event-sourcing-explicado-facil) con MongoDB · [guía](docs/flow/flow8.md)
- [x] 10 · [Consistencia eventual](https://www.netmentor.es/entrada/consistencia-eventual-microservicios) entre microservicios · [guía](docs/flow/flow9.md)
- [x] 11 · [Unificación de respuestas de API](https://www.netmentor.es/entrada/unificar-respuestas-api) con [ROP](https://www.netmentor.es/entrada/railway-oriented-programming) · [guía](docs/flow/flow10.md)
- [x] 12 · [Patrón SAGA](https://www.netmentor.es/entrada/patron-saga) para transacciones distribuidas · [guía](docs/flow/flow11.md)
- [x] 13 · [Health checks](https://www.netmentor.es/entrada/health-checks-asp-net) · [guía](docs/flow/flow12.md)
- [x] 14 · [Observabilidad](https://www.netmentor.es/entrada/monitorizacion-sistemas-distribuidos) con OpenTelemetry, Prometheus, Grafana y Zipkin · [guía](docs/flow/flow13.md)
- [x] 15 · [API Key](https://www.netmentor.es/entrada/explicacion-api-key) para las llamadas desde clientes · [guía](docs/flow/flow14.md)
- [x] 16 · [Rate Limiting](https://www.netmentor.es/entrada/rate-limiting) · [guía](docs/flow/flow15.md)
- [x] 17 · [.NET Aspire](https://www.netmentor.es/entrada/introduccion-net-aspire) (rama aparte en el original) · [guía](docs/flow/flow16.md)
<!-- progress:end -->

</details>

La lista de capítulos la genera `tools/docs/progress.py`: no se edita a mano. Una cifra entra en este archivo solo si tiene su evidencia.
