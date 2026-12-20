# Fragmentos sintéticos de Uruguay

En frontend/public/examples. Sin valor fiscal, incompletos y sin namespace salvo el caso XSD. En todos se espera aviso de esquema omitido o incompatible. Las firmas son ausentes o ficticias.

| Archivo | Resultado esperado |
|---|---|
| uy-factura.xml | e-Factura, base 100 e IVA 22 sin diferencia |
| uy-ticket.xml | e-Ticket |
| uy-rut.xml | RUT inválido |
| uy-receptor.xml | País incompatible |
| uy-cae.xml | Falta HNro |
| uy-rango.xml | Fuera de rango |
| uy-vencido.xml | CAE vencido |
| uy-serie.xml | Serie inválida |
| uy-fecha.xml | Fecha imposible |
| uy-iva.xml | IVA y total distintos |
| uy-total.xml | Diferencia en MntTotal |
| uy-descuento.xml | Descuento fuera de escala |
| uy-recargo.xml | Recargo negativo |
| uy-producto.xml | Importe de línea inconsistente |
| uy-usd.xml | Cambio positivo declarado |
| uy-cambio.xml | Cambio ausente |
| uy-registrado.xml | Comparar NomItem con factura |
| uy-retencion.xml | Retención y pago inconsistentes |
| uy-minima.xml | IVA mínimo 10 |
| uy-exenta.xml | No gravado 100 |
| uy-mixta.xml | Totales con componente no gravado |
| uy-credito.xml | Referencia a factura por igual monto |
| uy-parcial.xml | Nota por la mitad |
| uy-debito.xml | Nota de débito |
| uy-referencia.xml | Referencia incompleta |
| uy-global.xml | Sin atribución individual |
| uy-exportacion.xml | Reconocer tipo 121 únicamente, detalle ilustrativo |
| uy-remito.xml | Reconocer tipo 181 únicamente, detalle ilustrativo |
| uy-resguardo.xml | Reconocer tipo 182 únicamente, detalle ilustrativo |
| uy-contingencia.xml | Reconocer tipo 211 únicamente, detalle ilustrativo |
| uy-boleta.xml | Reconocer tipo 151 únicamente, detalle ilustrativo |
| uy-nota-exp.xml | Nota de exportación 122 |
| uy-sobre.xml | Dos identidades |
| uy-cantidad.xml | Cantidad distinta |
| uy-duplicado.xml | Identidad duplicada |
| uy-recibido.xml | AE recibido, sin inferir autorización |
| uy-rechazado.xml | BE y E04 |
| uy-mixto-ack.xml | Dos estados distintos |
| uy-desconocido.xml | Conservar ZZ0 y glosa |
| uy-reporte.xml | Rango invertido |
| uy-xsd.xml | Error XSD |
| uy-firma.xml | Firma no verificable. Alteración real cubierta por prueba efímera |
| uy-errores.xml | RUT, CAE, IVA y total |
