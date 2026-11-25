# Esquema oficial incorporado: MURIC_V_2.0.12

Archivo fuente preservado sin modificaciones: `schemas/MURIC_V_2.0.12.json`.

## Registro raíz

`MURIC` contiene seis campos en este orden:

1. `tipo_entidad` — int
2. `codigo_entidad` — int
3. `fecha_corte` — int, logicalType `date`
4. `creditos` — array de `credito`
5. `demograficos` — array de `demograficos`
6. `movimientos` — array de `movimiento`

## Insumos

| Insumo | Registro Avro | Número de campos |
|---|---|---:|
| Créditos | `credito` | 16 |
| Atributos (demográficos) | `demograficos` | 5 |
| Movimientos | `movimiento` | 25 |

## Observaciones para la implementación

- Los nombres reales de los arreglos son `creditos`, `demograficos` y `movimientos`.
- Las fechas Avro `logicalType: date` se almacenan como días enteros desde 1970-01-01; no se deben enviar como cadenas `yyyy-MM-dd` en el binario.
- Los campos `enum` deben coincidir exactamente con uno de los símbolos definidos en el JSON; no se debe normalizar ni inventar códigos.
- Los campos unión que incluyen `null` requieren respetar nulabilidad y valores por defecto del esquema.
- Este JSON define estructura y tipos Avro. No contiene por sí solo todas las reglas de negocio ni las reglas de validación del portal.

## Conteo de campos por sección

### Créditos

`identificacion_credito_entidad`, `identificacion_negocio_vehiculo_universalidad`, `tipo_identificacion`, `numero_identificacion`, `modalidad`, `codigo_producto`, `calidad_deudor`, `fecha_desembolso`, `fecha_vencimiento`, `valor_desembolsado`, `frecuencia_pago_capital`, `frecuencia_pago_intereses`, `tipo_tasa`, `tipo_garantia`, `moneda`, `marco_legal`.

### Demográficos / atributos

`identificacion_credito_entidad`, `tipo_identificacion`, `numero_identificacion`, `clave_atributo`, `valor_atributo`.

### Movimientos

`identificacion_credito_entidad`, `tipo_identificacion`, `numero_identificacion`, `calificacion_credito`, `estado`, `periodo_gracia`, `dias_mora`, `tasa_interes`, `spread_tasa_interes`, `saldo_capital`, `saldo_intereses`, `saldo_otros`, `modelo_provisiones`, `provision_prociclica`, `provision_contraciclica`, `provision_adicional_politica_entidad`, `provision_otros`, `cuota_esperada_capital`, `cuota_esperada_intereses`, `pago_recibido_capital`, `pago_recibido_intereses`, `valor_garantia`, `fecha_garantia`, `probabilidad_incumplimiento_credito`, `perdida_dado_incumplimiento`.
