# TileLab

<img src="docs/brand/TileLab-512.png" alt="Icono oficial de TileLab" width="128" height="128">

TileLab es la herramienta de Farga Studios para preparar recursos 2D dentro de DevelopmentSuite. La primera entrega funcional prevista es un generador de atlas PNG con regiones estables, salida genérica y lector MonoGame. El primer caso de validación será una carga representativa de SEALSWORN en Android. La decisión sobre integrarlo llegará después de medirla.

**TL1 · Catálogo de recursos.** Ejecuta `dotnet run --project src/TileLab.App -c Release` con .NET SDK 10 para crear un proyecto, importar PNG o carpetas y revisar dimensiones y huellas. La aplicación gratuita de Farga Studios usa Avalonia y conserva las fuentes originales. [Aceptación y pruebas](docs/ACEPTACION-TL1.md) · [Comparativa de códecs](docs/COMPARATIVA-CODECS.md) · [GitHub](https://github.com/Farga-Studios/TileLab). [Licencia MIT](LICENSE).

| Para revisar | Documento |
|---|---|
| Qué podrá hacer el usuario | [Requisitos](docs/REQUISITOS.md) |
| Qué se reutiliza y quién posee cada componente | [Arquitectura](docs/ARQUITECTURA.md) |
| Cómo se conservan identidades y se leen los atlas | [Formatos](docs/FORMATOS.md) |
| Cuándo se entrega y cuánto puede costar | [Hoja de ruta](docs/HOJA-DE-RUTA.md) |
| Cómo se demuestra corrección y rendimiento | [Plan de pruebas](docs/PLAN-DE-PRUEBAS.md) |
| Qué debe aprobar Manu | [Decisiones y riesgos](docs/DECISIONES.md) |

`src/` contiene Core, Infrastructure y App. `tests/` contiene las pruebas de integración, dominio y escritorio. `tools/CodecBench` permite repetir la comparativa de códecs. El primer hito de aceptación para distribución pública corresponde a TL8. El editor de mapas empieza después de evaluar el informe del laboratorio.

El formato nativo es .tlproj. Archivo → Abrir también migra proyectos TL1 a un archivo nuevo. [Formato](docs/FORMATO-TLPROJ.md) · [Aceptación](docs/ACEPTACION-TL1-1.md).
El diagnóstico de atlas se ejecuta con dotnet run --project tools/TileLab.Lab -c Release -- atlas proyecto.tlproj 512. [Mediciones](docs/MEDICION-MAXRECTS.md) · [Pruebas manuales](docs/ACEPTACION-TL2.md).
