# TL2 · Diagnóstico y aceptación

El ejecutable TileLab.Lab de la compilación conjunta admite los comandos siguientes desde PowerShell.

1. **Catálogo portable**. Crear un .tlproj desde el escritorio e importar una carpeta con una hoja y PNG individuales. Guardar y cerrar. Ejecutar `.\TileLab.Lab.exe atlas "C:\Proyectos\Zona á.tlproj" 512`. Se espera JSON con Valid=true, opciones, páginas, metadatos, secuencias, rectángulos y hashes de fuentes. El diagnóstico solo lee el proyecto.
2. **Regeneración**. Repetir el comando. Comparar coordenadas, IDs y secuencias excluyendo Elapsed. Repetir con 1024. Los IDs permanecen válidos aunque cambie la distribución.
3. **Perfiles de página**. Usar `.\TileLab.Lab.exe reales <proyecto.tlproj>` para comparar 512, 1024, 2048 y 4096. Para diez entradas del ensayo de la tienda se espera una página en cada tamaño, distinta ocupación y memoria cuadruplicada en cada salto.
4. **Heurísticas**. Ejecutar atlas con un cuarto argumento ShortSide, LongSide o Area. Comparar con las series públicas mediante `.\TileLab.Lab.exe sinteticos`. El tiempo puede variar por CPU. El validador comprueba geometría y referencias en cada pasada.
5. **Límites**. Con un recurso de más de 64 px, usar página 64. Se espera Valid=false, una explicación por ID y código de salida 2, sin páginas publicables. El comando no genera imágenes ni modifica el proyecto.
6. **Integración de fases**. Migrar los dos proyectos reales locales y repetir el diagnóstico después de moverlos. Los gráficos privados y rutas de máquina permanecen en las carpetas de aceptación. Las mediciones son de geometría CPU. La prueba de renderizado en Android corresponde a TL7.
