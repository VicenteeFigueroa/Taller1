# Reporte de Rendimiento Inicial (Before)

Se ejecutó el benchmark inicial sobre la aplicación base antes de implementar los cambios de arquitectura y middlewares (Taller 1).

**Herramienta utilizada:** `ab` (Apache Benchmark) desde WSL.
**Comando:** `ab -n 1000 -c 10 <url>` (1000 peticiones en total con una concurrencia de 10).
**Entorno:** ASP.NET Core 9 (Kestrel) en modo Development, conectado a SQLite local, escuchado en todas las interfaces.

---

## 1. Endpoint: Home (`GET /`)
Este endpoint devuelve el HTML generado por Razor Pages sin interactuar fuertemente con la base de datos de los enlaces.

- **Peticiones completadas:** 1000
- **Fallos:** 0
- **Requests per second:** 1749.84 [#/sec]
- **Time per request (mean):** 5.715 ms
- **Transfer rate:** 9003.80 [Kbytes/sec]

**Tiempos de Conexión (ms):**
| Métrica | Min | Media | Mediana | Max |
|---------|-----|-------|---------|-----|
| Total   | 2   | 4     | 3       | 161 |

---

## 2. Endpoint: Login (`GET /Login`)
Devuelve la página de autenticación de usuarios. Similar al Home pero con formularios y validaciones de antiforgery.

- **Peticiones completadas:** 1000
- **Fallos:** 0
- **Requests per second:** 1984.95 [#/sec]
- **Time per request (mean):** 5.038 ms
- **Transfer rate:** 11299.10 [Kbytes/sec]

**Tiempos de Conexión (ms):**
| Métrica | Min | Media | Mediana | Max |
|---------|-----|-------|---------|-----|
| Total   | 2   | 5     | 4       | 52  |

---

## 3. Endpoint: Short URL Redirect (`GET /aspnet`)
El endpoint dinámico que interactúa con la base de datos, incrementa los clics y devuelve una redirección `302 Found`. Es significativamente más pesado debido a la capa de persistencia (Entity Framework) escribiendo el nuevo valor de clics de forma concurrente en SQLite (Concurrency = 10 causó cuellos de botella por los bloqueos `wal`).

- **Peticiones completadas:** 1000
- **Fallos:** 0
- **Non-2xx responses:** 1000 (redirecciones)
- **Requests per second:** 104.22 [#/sec]
- **Time per request (mean):** 95.955 ms
- **Transfer rate:** 16.79 [Kbytes/sec]

**Tiempos de Conexión (ms):**
| Métrica | Min | Media | Mediana | Max |
|---------|-----|-------|---------|-----|
| Total   | 4   | 91    | 7       | 7537|

> **Observación importante:** El endpoint de redirección tuvo picos enormes de latencia (hasta 7.5 segundos en el percentil máximo). Esto se debe a que SQLite con acceso concurrente intensivo de escritura (10 hilos intentando incrementar el contador de clics al mismo tiempo) produce colisiones de escritura. La implementación de *Response Caching* evitará que peticiones repetidas golpeen la base de datos constantemente, lo que mejorará este punto masivamente.
