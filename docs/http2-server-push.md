# Análisis de Estrategias de Entrega de Assets: HTTP/2 Server Push vs Preload

Este documento evalúa las estrategias modernas de entrega de assets (CSS/JS) en el frontend de la aplicación *Shortly*, comparando **HTTP/2 Server Push** y **Resource Hints (Preload)**.

## 1. Análisis de Assets Actuales
Nuestra aplicación actualmente sirve dos assets críticos de CSS en la cabecera:
1. `bulma.min.css`: Framework CSS traído desde un CDN externo (jsDelivr).
2. `site.css`: Hoja de estilos local con las reglas específicas de nuestra aplicación.

Ambos son bloqueadores del renderizado (*render-blocking resources*), lo que significa que el navegador no mostrará la página en pantalla hasta que descargue y parsee ambos archivos.

## 2. Viabilidad de HTTP/2 Server Push
**Server Push** es una característica de HTTP/2 que permite al servidor enviar recursos proactivamente al cliente antes de que este los solicite (e.g. mandamos el `site.css` junto al HTML principal).

### Inconvenientes observados:
- **Sobrecarga de Caché:** Server Push ignora la caché del navegador. Si el usuario ya descargó `site.css` previamente, el servidor se lo enviará de nuevo gastando ancho de banda innecesario.
- **Deprecación en navegadores modernos:** Chrome y otros navegadores basados en Chromium han eliminado o deshabilitado el soporte de HTTP/2 Server Push por problemas de rendimiento en el mundo real.
- **Incompatibilidad con CDN:** No podemos hacer push del archivo `bulma.min.css` porque proviene de un dominio externo sobre el cual nuestro servidor no tiene control de la conexión HTTP/2.

## 3. Implementación Elegida: `<link rel="preload">`
Debido a la ineficiencia y caída en desuso de Server Push, la estrategia moderna y recomendada es el uso de etiquetas **Preload**.

Hemos agregado las siguientes etiquetas en el `<head>` de nuestro `_Layout.cshtml`:

```html
<link rel="preload" href="https://cdn.jsdelivr.net/npm/bulma@1.0.4/css/bulma.min.css" as="style" />
<link rel="preload" href="~/css/site.css" as="style" />
```

### Ventajas de esta solución:
- **Descubrimiento temprano:** El navegador sabe inmediatamente al parsear las primeras líneas del HTML que necesita descargar estos archivos, iniciando la conexión de red en paralelo sin tener que esperar a llegar a las etiquetas `<link rel="stylesheet">`.
- **Respeto a la caché:** Si el recurso ya está en la caché local del usuario, el navegador simplemente ignora el preload y no hace peticiones redundantes por la red.
- **Soporte cruzado (Cross-Origin):** Funciona perfectamente para recursos de terceros (como el CDN de Bulma), permitiendo iniciar la resolución DNS y la conexión TLS anticipadamente.

## Conclusión
Se descartó el uso de HTTP/2 Server Push debido a su deprecación en navegadores modernos y sus conflictos con la caché. En su lugar, el uso de Resource Hints (`preload`) ofrece una mejora inmediata y robusta en la métrica *First Contentful Paint (FCP)* de la aplicación Shortly.
