# 08 — Historias de Usuario

**Estado:** Definitivas tras cerrar la ronda.  
**Trazabilidad:** RF de `02`, C4/ER/saga de `03`, ADR de `06`.  
**Idioma UI:** español (P-34 A).

Formato: ID, título, historia, criterios, RF/ADR.

---

## HU-01 — Iniciar sesión, renovar y cerrar sesión

**Como** operador autenticable  
**quiero** entrar con usuario y contraseña, renovar la sesión y salir  
**para** usar admisión y reporte de forma segura.

**Criterios**
1. Login válido entrega access JWT de 15 min en el cuerpo y refresh en cookie HttpOnly.
2. Login inválido: 401, wrapper `succeeded=false`.
3. Tras 5 fallos en 15 min, 403 `USER_BLOCKED` y el front va a `/usuario-bloqueado`.
4. El bloqueo expira a los 15 min.
5. Refresh rota el token; reuso revoca la familia.
6. Logout revoca el refresh.
7. Polly no reintenta 401/403; topes por env.
8. README publica las credenciales sembradas.

**Traza:** RF-01, RF-02, RF-18, ADR-005, ADR-015.

---

## HU-02 — Capturar un envío

**Como** operador  
**quiero** capturar remitente, destinatario, ciudades, paquete y valor declarado  
**para** preparar la liquidación.

**Criterios**
1. Catálogo de 32 capitales desde API; Bogotá una vez.
2. Origen y destino pueden coincidir.
3. Validaciones P-21, P-22, P-25 en UI y API.
4. Dimensiones hasta 3 decimales; peso decimal > 0; valor declarado entero.
5. Query params de la URL se conservan al navegar.

**Traza:** RF-04, RF-05, RF-06, RT-05.

---

## HU-03 — Ver la liquidación antes de confirmar

**Como** operador  
**quiero** ver volumen, bruto, recargo, IVA y total al cambiar datos  
**para** confirmar con el valor correcto.

**Criterios**
1. Signals disparan `POST /cotizaciones` con debounce.
2. Parámetros salen de `GET` autenticado, no de constantes.
3. Volumen > 1.2 o valor > 1.500.000 bloquean confirmar y muestran error.
4. 5.1 kg liquida 45.200 de bruto (P-09 A) antes de recargo e IVA.
5. Los 3 ejemplos oficiales coinciden al centavo.
6. Un cambio de tarifa en BD se refleja en la siguiente cotización.

**Traza:** RF-07 a RF-10, RF-15, ADR-006, ADR-016.

---

## HU-04 — Confirmar, obtener remesa e imprimir

**Como** operador  
**quiero** confirmar la venta, ver el número de remesa e imprimir guía y factura  
**para** entregar el soporte al remitente.

**Criterios**
1. El backend ignora totales del cliente y recalcula.
2. Primera venta persistida: 1000001. Un rechazo no consume número.
3. Guía y factura HTML + `window.print`. Factura a nombre del remitente, mismo número de remesa.
4. Reimpresión usa datos persistidos.
5. Tras persistir, se publica `venta-registrada`; la UI no espera PDF/DIAN.

**Traza:** RF-11, RF-12, RF-13, RF-19, ADR-004, ADR-007.

---

## HU-05 — Consultar el reporte e reimprimir

**Como** coordinador (mismo usuario sembrado)  
**quiero** un grid de ventas con fecha, total, paginación y filtro por remesa  
**para** reimprimir guía y factura.

**Criterios**
1. Columnas: remesa, origen, destino, peso, valor declarado, fecha (America/Bogota), total, acciones.
2. Filtro por número de remesa y paginación.
3. Sin JWT: 401.
4. Cada fila imprime guía y factura.

**Traza:** RF-14, P-17 A, P-29 C, P-35 A.

---

## HU-06 — Quedar fuera si el usuario está bloqueado

**Como** sistema  
**quiero** expulsar al usuario bloqueado de cualquier pantalla  
**para** impedir que siga operando.

**Criterios**
1. Ruta `/usuario-bloqueado` sin navegación interna.
2. 403 `USER_BLOCKED` limpia sesión aunque el usuario esté en admisión o reporte.

**Traza:** RF-18, ADR-015.

---

## HU-07 — Evaluar parametrización en vivo

**Como** evaluador  
**quiero** cambiar un porcentaje en SQL Server y reiniciar la app  
**para** ver el nuevo cálculo sin recompilar.

**Criterios**
1. Seeding no pisa el valor cambiado.
2. Cotización y venta usan el valor nuevo.
3. No hay pantalla de administración de parámetros.

**Traza:** RF-03, RF-15, ADR-003.
