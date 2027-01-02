# Musa v2 · el dominio Musa sobre la plataforma distribuida

> El proyecto se llamó **Scattered** hasta el 30/12/2026; desde entonces todo se llama Musa, como su dominio.

El proyecto evoluciona **en su lugar** (rama `features/musa-v2`, nacida de `features/integration-flow`) para dejar el dominio de ejemplo (Products, Orders) y adoptar el dominio real de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep): las 9 tablas de Musa, una tienda online de arte en 12 países. Solo se usan dos fuentes: **SQLDeep** (dominio, datos, scripts y los 100 ejercicios) y **Musa** (la plataforma distribuida). El objetivo es un sistema evolutivo y no disruptivo, que pueda crecer en la nube sin atarse a un proveedor.

El trabajo sigue el *Plan estratégico FDE* (v4 desde el 29/12/2026, `Plan-estrategico-FDE-v4.pdf`; las estaciones 1 a 6 se firmaron con la v2, que tiene el mismo recorrido): diez estaciones, cada una con su entregable y su puerta. La v4 añade los anexos que usan las estaciones que faltan: **P** evaluación y archivo de evidencia, **O** operación y despliegue por escalones, **M** medición contra la línea base. No se pasa a la siguiente sin cruzar la puerta.

| Estación | Entregable | Estado |
|---|---|---|
| 1 · Intención | [Ficha de oportunidad](01-intencion.md) | **Firmada** el 28/12/2026 |
| 2 · Descubrimiento | [Bitácora, glosario y alcance](02-descubrimiento.md) | **Confirmada** el 28/12/2026 |
| 3 · Auditoría | [Tabla de auditoría](03-auditoria.md) | Cerrada |
| 4 · Tamaño justo y decisiones | [Registro de decisiones y riesgos](04-decisiones.md) | **Aprobada** el 28/12/2026 (D1–D16) |
| 5 · Spec | [Spec de una página](05-spec.md) y [anexo de contratos](05-contratos.md) | **Firmada** el 29/12/2026 |
| 6 · Arquitectura | [Diseño en siete secciones](06-arquitectura.md) y [`ARCHITECTURE.md`](../../ARCHITECTURE.md) v1 | **Cerrada** el 29/12/2026 (lector externo pendiente) |
| 7 · Construir, paso 1 · Plataforma | 1.1 [Línea base de no disrupción](../../tools/verificacion/README.md): 35/35 · 1.2 versiones centralizadas (`Directory.Packages.props`) · 1.3 .NET 8 → 10 LTS · 1.4 paquetes sin vulnerabilidades · 1.5 [imágenes con versión fija](#imágenes-con-versión-fija-paso-15) y RabbitMQ 4 · 1.6 [perfiles de compose](#perfiles-de-compose-paso-16) · 1.7 [SQL Server en el núcleo](#sql-server-en-el-núcleo-paso-17) | **Paso 1 completo** (1.1 a 1.7) |
| 7 · Construir, paso 2 · Datos | [Plan](07-paso2-datos.md): 2.1 referencia y arnés de los 89 ejercicios · 2.2–2.5 tablas por contexto · 2.6 Reportes · 2.7 usuarios por contexto | **Paso 2 completo** (2.1 a 2.7) |
| 7 · Construir, paso 3 · Mensajería | [Plan](08-paso3-mensajeria.md): sobre v2, contratos, inbox, outbox (D21), cola de muertos, `product-queue`, caos | **Paso 3 completo** (3.1 a 3.8): 0 perdidos y 0 duplicados con RabbitMQ y un consumer caídos |
| 7 · Construir, paso 4 · Catalog | [Plan](09-paso4-catalogo.md): servicio nuevo (D22), escrituras con outbox, reserva atómica que vence | **Completo** (29/12/2026) |
| 7 · Construir, paso 5 · Customers + Organization | [Resumen](10-paso5-clientes-organizacion.md): un proceso, dos contextos (D20), escrituras con outbox a su exchange | **Completo** (29/12/2026) |
| 7 · Construir, paso 6 · Sales | [Plan](11-paso6-ventas.md): servicio nuevo (D23), copias locales, saga, estados | **Completo** (29/12/2026) |
| 8 · Evaluar y blindar | [Suite, invariantes y evidencia](12-estacion8-evaluar.md): funciones de aptitud con archivo de evidencia por corrida (anexo P): `verificar.sh` y `caos.sh`, las reglas activas como invariantes | **Cruzada** el 30/12/2026 sobre `983eb12` |
| 9 · Integrar y desplegar | [Contracción por escalones](13-estacion9-desplegar.md) (anexo O): rutas por contexto en el gateway y aviso de obsolescencia, sombra, limitado y completo, con interruptor para volver | **Escalón 1 hecho**; 2 a 4 quedan para después (D24) |
| 10 · Medir y cerrar | [El criterio de éxito contra la evidencia](14-estacion10-medir.md) (anexo M) | **v1 cerrada** el 30/12/2026: 5 de 5 condiciones con evidencia; D24 queda para después |
| Nueva intención · Carga | [1000 pedidos a la vez](15-carga-1000-pedidos.md): escenario C1 con sus umbrales fijados antes de medir (anexos P y Q del plan v5) | **Cruzada** el 30/12/2026 sobre `4c5e805`: D25, D26 y D27 firmadas; el escenario C1 en verde 3 de 3, también en frío |
| Nueva intención · Musa Web | [Operar las 9 tablas desde Angular](16-musa-web.md): huecos de la API, contrato propuesto y escenarios W1 a W4 con sus umbrales | **Completa** el 30/12/2026 para uso local: las 9 tablas se operan desde Angular, con W1 a W4 en verde y D28 a D32 firmadas |
| Nueva intención · Demostración | [Enseñar Musa a costo cero](17-tunel.md): en la nube con GitHub Codespaces y un código de acceso (D35); alternativa desde la Mac con Tailscale (D34) | **Lista y ensayada** el 30/12/2026 en un Linux limpio. Sin publicar: falta el permiso de Codespaces |
| Nueva intención · Tienda | [Musa como tienda en línea](18-tienda.md): que alguien que no conoce Musa compre una obra en menos de 5 minutos y sin ayuda | **En construcción**: estaciones 1 a 6 firmadas el 30/12/2026 (D36 a D40); fases 1 a 5 de 6 completas; la 6, ensayada en la nube; falta [la prueba con tres personas](18-tienda-prueba.md) |
| Nueva intención · Un solo diseño | [La tienda y Musa Web se ven como un solo producto](19-un-solo-diseno.md) | **Completa**: construida y aprobada el 31/12/2026 (D41 a D45) |
| Nueva intención · El HTML en su propio archivo | [Musa Web y la tienda con `templateUrl`](20-template-url.md) | **Construida** el 31/12/2026 (D46) |
| Nueva intención · Arquitectura por funcionalidades | [El mismo árbol en Musa Web y la tienda](21-feature-based.md) | **Construida** el 31/12/2026 (D47 a D49) |
| Nueva intención · Una carpeta por componente | [Los archivos de cada componente, juntos](22-una-carpeta-por-componente.md) | **Construida** el 31/12/2026 (D50) |
| Nueva intención · Lint | [Revisar el código al escribirlo](23-lint.md) | **Construida** el 31/12/2026 (D51) |
| Nueva intención · Signal Forms | [Todos los formularios con señales](24-signal-forms.md) | **Construida** el 31/12/2026 (D52 a D54) |
| Nueva intención · SQL Server en lugar de MySQL | [Lo que usa MySQL pasa a SQL Server](25-mysql-a-sql-server.md) | Estación 1 **propuesta** el 31/12/2026 |
| Nueva intención · CQRS en el catálogo | [Leer y escribir por separado, y medir si compensa](26-cqrs-catalogo.md) | **Construida y medida** el 01/01/2027 (D55 a D59): Q1 a Q8 en verde, resultado aceptado |
| Nueva intención · Un archivo por tipo | [Cada clase en un archivo con su nombre](27-un-archivo-por-tipo.md) | **Construida y verificada** el 02/01/2027: resultado aceptado |
| Nueva intención · Interfaces | [Cada interfaz en su archivo, dentro de `Interface/`](28-interfaces-en-su-archivo.md) | **Construida y verificada** el 02/01/2027: resultado aceptado |

### Qué está demostrado hoy
Lo comprobado, lo estimado y lo pendiente, por separado (regla del plan v4). Cada fila comprobada tiene su archivo en `tools/verificacion/evidencia/` (`evidencia.sh resumen`). Actualizada el 30/12/2026.

| Afirmación | Estado | Evidencia |
|---|---|---|
| Un pedido se crea de punta a punta por el gateway, Sales, Catalog y Customers (criterio 1) | Comprobado | `flujos.sh` desde `b4b39f9` |
| Lo que funcionaba antes sigue funcionando | Comprobado | `verificar.sh`: 100/100 flujos y 143/143 pruebas en 8 proyectos |
| Ningún pedido se pierde ni se vende dos veces aunque caiga RabbitMQ, un consumer, Sales o Catalog (criterio 2) | Comprobado | `caos.sh` con fases A, B y C: 0 perdidos, 0 duplicados y el stock exacto; más de 800 mensajes acumulados sin falla (límite de fallo ≤ 0,4 %) |
| Los consumers se recuperan solos tras reiniciar RabbitMQ | Comprobado | Las 7 colas recuperan su consumer en 10 a 18 s (antes `sales-copies` no volvía: arreglado en `405df53`) |
| Los datos distribuidos son fieles al Musa original | Comprobado | 16/16 tablas y 89/89 ejercicios iguales a `musa_referencia` |
| Cada contexto solo toca lo suyo | Comprobado | 41/41 comprobaciones de fronteras |
| Cada regla de negocio activa tiene prueba | Comprobado | 29/29 reglas |
| Cabe en la Mac de 8 GB | Comprobado | Núcleo 2 082 de 3 072 MiB; .NET 2 113 de 2 560 MiB |
| Se reconstruye desde cero con un comando | Comprobado | 2 min 23 s en un clon vacío (ver abajo) |
| El sistema es entendible por alguien ajeno | Pendiente | Prueba de lectura externa de la estación 6 |
| Sales y Catalog pueden sustituir a Orders y Products | Pendiente | Estación 9, por escalones |
| 1000 pedidos a la vez conservan las invariantes (sin sobreventa, idempotencia, estados, stock devuelto, mensajería limpia) | Comprobado | `carga.sh`, escenario C1: en todas las corridas, también antes de D25 (verificado en las bases) |
| Bajo esa carga no hay errores de servidor | Comprobado; en frío, una sola corrida | Con D25 y D26, 0 errores 5xx en 4 de 4 corridas que no eran la primera tras reiniciar; la primera tras reiniciar dio 11 × 503 de Catalog (antes de D25: 11 a 22 en 3 de 4). Con D27, 3 de 3, también la primera tras reiniciar |
| Vault no está en el camino de cada petición | Comprobado | De unas 14 000 peticiones por corrida a 0–6 (D25 y D26) |
| Tiempo de respuesta al crear: p95 < 2 s | Comprobado en 3 de 3 corridas sobre `4c5e805` | Antes lo rompieron 2 primeras corridas tras reiniciar; la causa del arranque lento no está diagnosticada |

Reglas que gobiernan todo el recorrido:
- **Diagnostica antes de recetar.**
- **Lo que no está escrito está fuera de alcance.**
- **Una decisión que no está escrita no existe.**
- **Un monolito que funciona vale más que microservicios que se caen.**

## Deuda encontrada en el camino
Lo que ya estaba roto antes de empezar. Se anota para no confundirlo con una regresión, y se arregla en su propio commit.

| Encontrada en | Qué | Causa | Estado |
|---|---|---|---|
| Paso 1.2 | `SubscriptionControllerTest` fallaba con 500 | **Verificada en el 1.4:** `TestServer` de `Mvc.Testing` 6.0.2 no implementa `PipeWriter.UnflushedBytes`, que `System.Text.Json` usa desde .NET 8 al escribir la respuesta. (La hipótesis anotada en el 1.2, la falta de `VAULT-TOKEN`, era incorrecta: la prueba usa un publicador falso) | **Resuelta en el 1.4** (`Mvc.Testing` 10.0.16) |
| Paso 1.2 | Advertencia `NETSDK1206` (`SQLitePCLRaw`, `alpine-x64`) en 8 proyectos | La traía `AspNetCore.HealthChecks.UI` 6.0.4 | **Resuelta en el 1.4** (HealthChecks.UI 9.0.0) |
| Paso 1.3 | **14 paquetes con vulnerabilidades conocidas** (1 crítica, 7 altas, 6 moderadas), que ya estaban con net8.0 y que NuGet destapó al auditar las dependencias transitivas | `AspNetCore.HealthChecks.UI` 6.0.4 traía 8; `MongoDB.Driver` 2.19 traía SharpCompress y Snappier; `HealthChecks.MySql` traía MySqlConnector; `Microsoft.AspNetCore.Mvc` 2.2 traía Cryptography.Xml; los OpenTelemetry alpha traían OpenTelemetry.Api 1.8.0; `Aspire.Hosting.AppHost` y `MySql.EntityFrameworkCore` traían System.Drawing.Common (crítica) | **Resuelta en el 1.4**: `dotnet list package --vulnerable --include-transitive` no encuentra ninguna; la auditoría completa vuelve a estar activa |
| Paso 3.2, 29/12/2026 | `ejercicios.sh` dio **89/89 con SQL Server muerto** | Las dos «salidas» eran el mismo error de Docker, así que salían iguales: el arnés no comprobaba que la base respondiera | **Resuelta:** falla si SQL Server no responde antes de empezar, si un ejercicio no deja salida o si `sqlcmd` reporta un error de conexión. Probado con la base apagada: sale con 1 |
| Paso 3.2, 29/12/2026 | SQL Server muerto por falta de memoria (`OOMKilled`, salida 137) | Por defecto toma hasta el 80 % de la memoria que ve (la VM de Docker, 4 GB); con los 89 ejercicios creció hasta tumbarse | **Resuelta:** `crear-bases.sql` fija `max server memory` en 1 024 MB (idempotente). Medido después: 0,9–1,1 GiB, sin OOM, `verificar.sh` en verde |
| Paso 3.2, 29/12/2026 | HealthChecks.UI fallaba cada 10 s en Orders desde el paso 1.4 | HealthChecks.UI.Core 9.0.0 usa `IdentityModel` sin declararlo | **Resuelta** en `78e5e39`: `IdentityModel` 5.2.0 declarado |
| CI, 29/12/2026 | `SubscriptionControllerTest` no corre en GitHub: necesita Consul | `SecretManager` resuelve la dirección de Vault con Consul **al registrar los servicios** (`BuildServiceProvider().Result`), antes de que una prueba pueda reemplazar el descubrimiento | Marcada `[Trait("Category", "Integration")]`: el CI corre las 11 unitarias y `verificar.sh` las 12. **Pendiente:** resolver Vault de forma diferida para que la prueba sea hermética |
| Paso 1.3 | Una corrida de la línea base dio 20/35: la primera escritura de producto no obtuvo respuesta HTTP y no llegó a la base | **Causa raíz, encontrada en el 1.4: una fuga de conexiones en los consumers** (ya existía en `integration-flow`). `RabbitMQMessageConsumer` volvía en cuanto se suscribía, sin cerrar nada, y `ConsumerHostedService` lo llamaba en un bucle sin pausa: cada vuelta abría otra conexión. `Orders.Consumer` llegó a **827 conexiones** abiertas en RabbitMQ; el Mac se quedó sin memoria (8,3 de 9,2 GB de swap) y los consumers murieron con `OutOfMemoryException` y un «Stack overflow» sin pila. Los contenedores de observabilidad encendidos solo lo aceleraban | **Resuelta**: el consumo espera a que lo cancelen y cierra canal y conexión (los `#5` y `#6` del código original); una falla espera 5 s y reconecta (`#3`); `PUT …/start` ahora sí reinicia. Medido: 1 conexión por consumer y cola, igual tras 3 corridas y 5 reinicios; 35/35 en las tres. `levantar.sh` avisa si queda menos de 1,5 GB de swap libre |

## Reconstrucción desde cero (29/12/2026; repetida el 30/12/2026)
**Repetida el 30/12/2026 sobre `abe33f8`**, con el mismo procedimiento: un comando levantó todo en **1 min 58 s** (13/13 servicios sanos, más que los 10 de la primera vez) y `verificar.sh` en el clon dio todo en verde: 100/100 flujos, 143/143 pruebas, memoria, 16/16 tablas, 89/89 ejercicios, 41/41 fronteras y 29/29 reglas (evidencia `20261230-064438-verificar-reconstruccion.json`). Al devolver los contenedores originales, Products.Api.Write arrancó antes de que la infraestructura restaurada respondiera y se quedó colgado; una segunda pasada de `levantar.sh` lo levantó, y desde ahora detiene el intento colgado antes de arrancar otro. Datos originales intactos (el pedido 246 responde) y `verificar.sh` sobre ellos en verde.

Prueba de la condición 5 del criterio de éxito («se reconstruye desde cero con un comando»):
1. Los contenedores del núcleo de esta Mac se detuvieron y se renombraron a `*-respaldo`, con sus volúmenes, para no tocar sus datos.
2. Se clonó la rama en una carpeta vacía: sin `.env`, sin binarios, sin volúmenes, y con otro nombre de proyecto de compose.
3. Se corrió **un comando**, `tools/verificacion/levantar.sh`. En **2 min 23 s** creó el `.env` con 6 contraseñas, los 6 contenedores, las bases, la referencia, los contextos y los usuarios; compiló y arrancó los 10 servicios (10/10 sanos).
4. `verificar.sh` en el clon: **todo en verde**. 35/35 flujos, 9/9 pruebas, memoria 2 264 MiB, 16/16 tablas, 89/89 ejercicios y 41/41 fronteras.
5. Se borró el clon con sus volúmenes (`docker compose down -v`) y se devolvieron los contenedores originales. Sus datos siguen ahí (223 eventos; el pedido `a32dfd7f…` responde) y `verificar.sh` sobre ellos también da todo en verde.

## Runtime .NET 10 (corrección del 29/12/2026)
Hasta aquí las líneas base corrieron en el runtime **11**: la Mac solo tenía los runtimes 8, 9 y 11, y `levantar.sh` usaba `DOTNET_ROLL_FORWARD=Major`. Se instalaron los runtimes .NET 10.0.16 y ASP.NET Core 10.0.16 con `dotnetup`, a nivel de usuario. Se quitó el roll-forward, y `levantar.sh` ahora se niega a arrancar si falta el runtime 10. Verificado con `lsof`: los 10 servicios cargan `Microsoft.AspNetCore.App/10.0.16`. Resultado: línea base 35/35 y 9/9 pruebas, ahora en el runtime de destino.

## Imágenes con versión fija (paso 1.5)
Ninguna imagen usa `latest` ni una etiqueta flotante: la misma etiqueta da siempre los mismos binarios, en el Mac y en la nube. Las que antes eran `latest` se fijaron en **la versión que ya corría** (mismo ID de imagen): para ellas el cambio es solo de nombre.

| Contenedor | Antes | Ahora | Cambio real |
|---|---|---|---|
| `rabbitmq` | `3.8.34-management-alpine` (sin soporte desde 2022) | `4.4.2-management` | **Sí**: ver abajo |
| `consul` | `hashicorp/consul:latest` | `2.1.0` | No |
| `vault` | `hashicorp/vault:latest` | `2.2.1` | No |
| `MongoDb` | `mongo:latest` | `9.0.4` | No |
| `MySql` | `mysql:8.0` | `8.0.46` | No (sale con el paso de datos: el catálogo pasa a SQL Server, D2) |
| `mongo_graylog` | `mongo:4.2` | `4.2.24` | No |
| `open_telemetry_collector` | `latest` | `0.165.0` | No |
| `prometheus` | sin etiqueta | `v3.16.0` | No |
| `grafana` | sin etiqueta | `13.3.1` | No |
| `zipkin-traces` | `latest` | `3.6.1` | No |
| Graylog y Elasticsearch | `4.2.5`, `7.10.2-oss` | Igual (ya fijas) | Salen del perfil `nucleo` en el 1.6 (D12) |

**RabbitMQ 3.8 → 4.4.** De 3.8 no se puede saltar a 4 conservando los datos del nodo (exige pasar por 3.9 … 3.13 con *feature flags*), así que el contenedor se recreó **con un volumen nuevo**: las colas, exchanges, enlaces y la política de mensajes muertos vienen de `definitions.json`. Lo único que había en el nodo eran 61 mensajes de `product-queue`, una cola de integración **sin ningún consumidor**; se respaldaron en `tools/local-development/logs/` (fuera de git). El resto conserva sus volúmenes: Mongo y MySQL tienen los mismos datos que antes.

Un cambio de comportamiento: RabbitMQ 4 **no crea el usuario por defecto** cuando hay definiciones que cargar al arrancar («Will not seed default virtual host and user»), y los servicios fallaban con «invalid credentials». `MusaAdmin` y sus permisos pasan a `definitions.json`, con el hash de la misma contraseña de desarrollo de `rabbitmq.conf`. Es lo que Musa ya había hecho con la 3.9 ([capítulo 3](../flow/flow3.md)) antes de bajar a 3.8 ([capítulo 12](../flow/flow12.md)). `RabbitMQ.Client` 6.8.1 habla AMQP 0-9-1, que la 4 sigue soportando. Queda un aviso de función obsoleta (`management_metrics_collection`), que no afecta.

Verificado: 35/35 en tres corridas seguidas; 13 conexiones de los servicios, las mismas que con 3.8.

## Perfiles de compose (paso 1.6)
`docker compose up -d` ya no levanta los 12 contenedores, solo el **núcleo**: lo que los servicios necesitan para funcionar. Lo demás son perfiles que se encienden cuando se necesitan (la cabecera de `docker-compose.yaml` trae los comandos):

| Perfil | Contenedores | Memoria medida (servicios en marcha) |
|---|---|---|
| *(núcleo, sin perfil)* | RabbitMQ, Consul, Vault, MongoDB, MySQL | **810–1 198 MiB** de 3 072 (criterio de éxito 5). Varía entre corridas: Vault pasó de 66 a 300 MiB y MySQL ronda 400–430. Con SQL Server (paso 1.7): **1 990 MiB** |
| `observabilidad` | collector de OpenTelemetry, Prometheus, Grafana, Zipkin | 1 192 MiB (Grafana sola, 835) |
| `logs` | Graylog, Elasticsearch, su MongoDB | No medido en este paso; Elasticsearch sola midió 572 MiB y tiene un límite de 1 GB (D12: sale del núcleo) |

La función de aptitud «Memoria» ya es un comando: [`tools/verificacion/memoria.sh`](../../tools/verificacion/README.md) mide el núcleo con `docker stats`, muestra aparte lo que corra de los perfiles y sale con 1 si el núcleo pasa de 3 GB o le falta un contenedor. Cuando entre SQL Server (paso 1.7) pasa a ser parte del núcleo y se mide con él.

Los servicios funcionan igual sin los perfiles: la línea base dio 35/35 con el núcleo solo y con `observabilidad` encendido.

**Encontrado al medir:** con el perfil `observabilidad` encendido, Zipkin no recibía ninguna traza. No era por los perfiles: desde el [capítulo 16](../flow/flow16.md) la telemetría vive en los `ServiceDefaults` de Aspire, que solo exportan si existe `OTEL_EXPORTER_OTLP_ENDPOINT`, y esa variable solo la define el AppHost. Con `dotnet run` (como en `levantar.sh`) los servicios no mandaban nada. Ahora `levantar.sh` la define cuando el collector corre, con un `OTEL_SERVICE_NAME` por servicio. Resultado: los 10 servicios aparecen en Zipkin, una petición por el gateway público forma una sola traza `api.public` → `services.orders`, y Prometheus recibe las métricas HTTP. También aparece un servicio `dotnet-cli`: es el propio `dotnet run`, que hereda la variable; no afecta.

## SQL Server en el núcleo (paso 1.7)
La instancia única de D2 ya es parte del núcleo: `musa-v2-sqlserver`, con la misma imagen que SQLDeep pero con versión fija (`2022-CU28-GDR1-ubuntu-22.04`, SQL Server 16.0.4335.5; el mismo ID de imagen que el `2022-latest` de SQLDeep).

| | |
|---|---|
| Puerto | **1434** en el Mac (1433 dentro de la red). El 1433 queda para `musa-v2-sqlserver`, el de SQLDeep, que sigue siendo la fuente de los datos y de los ejercicios |
| Datos | Volumen propio `musa_sqlserver-data`: nada se comparte con SQLDeep |
| Bases | `musa_catalogo`, `musa_ventas`, `musa_clientes`, `musa_organizacion` y `musa_reportes` (D3; las 4 de contexto pasaron a inglés con D19: `musa_catalog`, `musa_sales`, `musa_customers`, `musa_organization`), **vacías**: tablas, usuarios por contexto y datos llegan con el paso 2. `levantar.sh` corre `tools/sqlserver/crear-bases.sql` en cada arranque (idempotente) |
| Contraseña de `sa` | En el `.env` de la raíz, **ignorado por git** y con permisos `600`. `tools/sqlserver/preparar.sh` lo crea con una contraseña aleatoria si no existe, y nunca la imprime. Sin `.env`, `docker compose` se niega a arrancar y dice cómo crearlo. Para conectarte desde VS Code: `localhost,1434`, usuario `sa`, contraseña con `grep MUSA_SQL_SA_PASSWORD .env` |
| Salud | Un `healthcheck` con `sqlcmd`; `levantar.sh` espera a que esté sano antes de crear las bases |

**Medido:** SQL Server usa **1,14 GiB** recién arrancado y vacío, casi el doble de los 637 MiB anotados en D2 (aquel era el de SQLDeep, medido en otro momento). Con él, el núcleo mide 1 990 MiB: dentro de los 3 GB, pero con 1 GB de margen, no 2. **Los dos SQL Server a la vez no caben**: detén `musa-v2-sqlserver` mientras trabajas en Musa (`levantar.sh` lo lista en su aviso de memoria). Verificado: línea base 35/35; `memoria.sh` OK.

## Tarjetas: Orders deja de guardarlas (29/12/2026)
Hasta hoy cada pedido nuevo guardaba en Mongo el número de tarjeta y el CVV en claro (`OrderCreated` v1), los publicaba en RabbitMQ dentro del mensaje de dominio y los devolvía en `GET /order/{id}`. Guardar el CVV está prohibido por PCI DSS en cualquier caso. Desde este cambio (D13, regla `R-sin-datos-de-pago`):
- la API **sigue aceptando** `paymentInformation` (el contrato HTTP no cambia; `flujos.sh` sigue mandándola), pero **no se guarda**: el evento se escribe con `PaymentInformation = null`;
- **no viaja** en el mensaje a RabbitMQ y **no vuelve** en la respuesta, tampoco la de los pedidos viejos.

Verificado: 3 pruebas unitarias (que fallan si la tarjeta vuelve al evento, probado), y 2 comprobaciones nuevas en `flujos.sh`, que crece a **37/37**. **Purgados el mismo día:** los **68** eventos viejos que la tenían (no 61: un primer conteo buscaba solo el número de prueba `4111…`, y 7 eventos tenían otras tarjetas). `tools/operacion/purgar-tarjetas.sh` es un script del operador: por defecto solo muestra qué encontraría, con `--aplicar` pide escribir `PURGAR`, y es idempotente. Verificado: 0 eventos con número o CVV, los 243 eventos siguen ahí y el pedido viejo `a32dfd7f…` se lee igual. Al probarlo apareció un error del propio script (`docker exec -i` se comía la confirmación); se corrigió antes de aplicar.

## Lo que el paso 1.4 dejó fuera a propósito
Sin vulnerabilidades conocidas, pero sin la última versión. Cada uno cambia la API de Musa y merece su propio paso:

| Paquete | Versión | Disponible | Por qué no ahora |
|---|---|---|---|
| RabbitMQ.Client | 6.2.2 → **6.8.1** | 7.x | La 7 es asíncrona de punta a punta: reescribe publishers y consumers de `Shared.Communication`. Por eso `HealthChecks.Rabbitmq` queda en 8.0.2 (la 9 exige la 7) |
| Aspire.Hosting.AppHost | 13.6.5 | 17.x | Cambio de versión mayor del SDK; entra cuando el AppHost orqueste todo el sistema |
| Yarp.ReverseProxy | 1.1.2 | 2.x | Se revisa al rehacer las rutas del gateway por contexto |
| Swashbuckle, Serilog, Consul, VaultSharp | Las de 2021–2022 | Más nuevas | Sin vulnerabilidades; se actualizan cuando su pieza cambie |
| MongoDB `Guid` | `CSharpLegacy` (subtipo 3) | `Standard` (subtipo 4) | Los 127 eventos guardados están en subtipo 3; pasar a 4 es una migración de datos aparte |
