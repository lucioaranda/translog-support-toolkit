# Casos de soporte
Subir los archivos de frontend/public/examples. Son escenarios sintéticos reducidos, sin autorización ni firma válida. Se esperan además observaciones de XSD, TED o firma por omisiones intencionales. Comparar factura con registrado y con las notas, y multiple con resultados.

| Archivo | Resultado que se busca |
|---|---|
| cl-factura.xml | Neto 10000, IVA 1900 y total 11900 |
| cl-exenta.xml | Exento 10000 sin IVA |
| cl-rut.xml | DV incorrecto |
| cl-iva.xml | IVA esperado 1900 |
| cl-total.xml | Total esperado 11900 |
| cl-descuento.xml | Descuento 10 %, neto 9000 |
| cl-recargo.xml | Neto 11000 |
| cl-adicional.xml | Código 24 suma 3150 |
| cl-compra.xml | Código 15 retiene 1900 |
| cl-folio.xml | Folio fuera del rango CAF |
| cl-caf.xml | Tipo CAF distinto |
| cl-ted.xml | Monto del TED distinto |
| cl-firma.xml | XMLDSig incompatible |
| cl-xsd.xml | Falta Folio |
| cl-exportacion.xml | USD 10000 a CLP 9000000 |
| cl-moneda.xml | Moneda desconocida y conversión distinta |
| cl-anula.xml | Anulación referenciada |
| cl-parcial.xml | Corrección parcial por 5950 |
| cl-texto.xml | Texto con importe cero |
| cl-referencia.xml | Folio fiscal inválido |
| cl-debito.xml | Ajuste por nota de débito |
| cl-nc-exportacion.xml | Crédito sobre 110 |
| cl-nd-exportacion.xml | Débito sobre 110 |
| cl-guia.xml | Traslado interno sin valor |
| cl-boleta.xml | Boleta tipo 39 |
| cl-boleta-exenta.xml | Boleta tipo 41 |
| cl-rechazo.xml | QueryEstUp RSC |
| cl-desconocido.xml | Conserva la glosa ficticia |
| cl-multiple.xml | Dos facturas por separado |
| cl-resultados.xml | Uno aceptado, uno rechazado, detalle de folio 2 |
| cl-registrado.xml | Misma identidad e importes distintos |
| cl-errores.xml | DV, fecha, monto y línea incorrectos |
