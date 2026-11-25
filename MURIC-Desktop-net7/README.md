# MURIC Desktop — Opción 2 (Superfinanciera Archivos)

Aplicación de escritorio Windows en C# / WPF / .NET 8. Este repositorio es el primer esqueleto funcional de interfaz y lectura tabular; todavía NO produce un `.avro.p7z` válido.

## Decisiones
- WPF y .NET 8.
- Fuentes mixtas: Excel/CSV inicialmente y adaptadores de base de datos mediante `IDataSourceReader`.
- Sin API REST, JWT ni transmisión automática.
- Arquitectura por capas: Domain, Application, Infrastructure y Desktop.

## Ejecutar
Requiere Windows y .NET 8 SDK:

```powershell
dotnet restore
dotnet build .\MURIC-Desktop.sln
dotnet run --project .\src\MURIC.Desktop\MURIC.Desktop.csproj
```

## Bloqueos antes de generar archivos regulatorios
1. Incorporar el archivo oficial vigente de esquema MURIC (créditos, atributos y movimientos), incluyendo tipos, nulabilidad, orden y reglas.
2. Confirmar formato de AVRO y codec Snappy requerido por el esquema/validador. El historial del documento técnico reporta Snappy como obligatorio desde la versión 8.
3. Definir el proveedor de firma autorizado, tipo de certificado, acceso a clave privada, algoritmo y estructura exacta del contenedor `.p7z` PKCS#7.
4. Implementar y probar conectores de base de datos que se usarán (motor, servidor, autenticación, consultas y permisos).
5. Validar el resultado con el validador oficial de la SFC antes de usarlo en producción.

## Importante
`AvroWriterPlaceholder` y `SignatureProviderPlaceholder` fallan deliberadamente con mensajes claros. No generan archivos simulados ni firmas falsas. El `.p7z` es un contenedor firmado y no debe implementarse como un ZIP renombrado.

## Convención de nombre
`T{tipoEntidad}_C{codigoEntidad}_muric_{DDMMAAAA}.avro.p7z`

## Opción 2 en el portal
Según el documento técnico aportado, la carga se realiza en el portal SFC mediante proceso `ModelosNoEstandarizados`, tipo de reporte `MURIC`, con rol `Transmisión MURIC`.

## Fuentes mixtas
- CSV y XLSX: `TabularFileReader`.
- Base de datos: `DatabaseSourceReader` mediante ADO.NET `DbProviderFactory`. La ruta `.json` entregada al lector contiene `providerInvariantName`, `connectionString` y `query`.
- `CompositeDataSourceReader` enruta automáticamente según extensión.
- Los proveedores ADO.NET (por ejemplo SqlClient u Oracle Managed Data Access) deben instalarse/registrarse y habilitarse en el despliegue. Las cadenas de conexión de ejemplo son ilustrativas: no usar contraseñas en archivos compartidos ni en el repositorio.

## Esquema incorporado
Se incorporó el archivo oficial entregado `schemas/MURIC_V_2.0.12.json` y un lector de metadatos (`JsonMuricSchemaCatalog`). El esquema define el registro raíz `MURIC` con los arreglos `creditos` (16 campos), `demograficos` (5 campos) y `movimientos` (25 campos). Ver `docs/ESQUEMA-MURIC-2.0.12.md`.

La lectura del esquema es el primer paso de integración; todavía falta implementar la conversión de los datos de entrada a `GenericRecord`, el escritor binario AVRO con codec Snappy y la firma PKCS#7 real. No se debe usar en producción hasta superar pruebas con el validador SFC.
