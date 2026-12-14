# Extractor de Fotogramas

Programa para Windows que extrae fotogramas de un video a imágenes PNG y genera un reporte con los hashes SHA-256 y SHA-512 del video original y de cada fotograma. Es portable: no requiere instalación y trae FFmpeg incluido.

## Descarga

Descarga el archivo `ExtractorFotogramas-<versión>-portable.zip` de la [última versión](https://github.com/aalonzolu/extractor-fotogramas/releases/latest), descomprímelo y abre `ExtractorFotogramas.exe`.

Funciona en Windows 8, 8.1, 10 y 11, que ya traen .NET Framework 4.5 o superior.

## Qué hace

- Extrae momentos sueltos, rangos `desde – hasta` o todo el video. Los tiempos se escriben como en el reproductor (horas, minutos, segundos) y se validan contra la duración del video.
- De cada segundo `T` extrae todos sus fotogramas, del instante `T` hasta antes de `T+1`.
- Guarda cada extracción en una carpeta nueva, `Fotogramas_<video>_<epoch>`, junto al video original o en la carpeta que se elija. Si el video está en un disco de solo lectura (DVD, bloqueador de escritura), lo detecta y pide elegir otra carpeta.
- El reporte `hashes_fotogramas.txt` incluye SHA-256 y SHA-512 del video y de cada fotograma, el formato del video, los tiempos solicitados y la versión y parámetros de FFmpeg usados.
- Antes de extraer estima cuántos fotogramas saldrán y cuánto espacio ocuparán, y no deja empezar si no hay espacio suficiente en el disco.
- Videos con datos dañados: decodifica con `-flags2 +showall` para recuperar los fotogramas en vez de descartarlos (no altera videos sanos), cuenta los errores de decodificación y compara los fotogramas extraídos con los del archivo. Todo queda anotado en el reporte.
- Flujos de video sin contenedor (`.h264`, `.h265` exportados de DVR): como no indican su velocidad y FFmpeg asume 25 fps, el programa pide la velocidad real y estima la duración contando paquetes.
- Detecta fotogramas sobreescritos por marcas de tiempo repetidas (videos de frecuencia variable).
- Soporta rutas de más de 260 caracteres (vía `\\?\` en Win32), sin renombrar el video.

## Compilar

Requiere el .NET SDK 10 (lo fija `global.json`); compila desde Windows, macOS o Linux.

```sh
dotnet build src -c Release -o build
```

El programa busca FFmpeg en este orden: `ffmpeg\`, `ffmpeg\bin\`, junto al `.exe` y por último en el `PATH`.

## Pruebas

Las pruebas generan videos de muestra con FFmpeg y pasan por el mismo código del programa: análisis del video, extracción de segundos completos y del video entero, flujos `.h264` y `.h265` de DVR con la velocidad indicada por el usuario, rutas de más de 260 caracteres y el reporte de hashes, que comparan contra hashes calculados aparte. Corren en Windows:

```bat
set FFMPEG_DIR=C:\ruta\de\ffmpeg\bin
dotnet test tests/ExtractorFotogramas.Tests
```

Sin `FFMPEG_DIR` buscan FFmpeg en el `PATH`.

El workflow [`build.yml`](.github/workflows/build.yml) corre en cada push y en cada pull request: compila, arma el ZIP portable con FFmpeg (verificando su SHA-256), ejecuta las pruebas con ese FFmpeg, abre el programa del paquete para comprobar que arranca y encuentra FFmpeg, y deja el ZIP como artefacto de la corrida.

## Publicar una versión

1. Sube `<Version>` en `src/ExtractorFotogramas.csproj` y haz commit.
2. Sube la etiqueta con esa misma versión:

```sh
git tag v1.7.1
git push origin v1.7.1
```

El workflow [`release.yml`](.github/workflows/release.yml) comprueba que la etiqueta coincida con la versión del proyecto, corre el mismo build con todas las pruebas y solo si pasan publica el ZIP como release, con su SHA-256 en las notas. También se puede lanzar a mano desde la pestaña **Actions**, indicando la versión.

## Política de firma de código (Code signing policy)

El ejecutable `ExtractorFotogramas.exe` de cada versión se firma solo si se compiló en GitHub Actions a partir del código de este repositorio, con el workflow [`release.yml`](.github/workflows/release.yml), y después de pasar todas las pruebas. Nada compilado en otra máquina se firma.

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

La solicitud a SignPath Foundation está en trámite; hasta que se apruebe, las versiones se publican sin firmar.

**Roles**

- *Committers* y revisores: [@aalonzolu](https://github.com/aalonzolu)
- Aprobadores (*approvers*): [@aalonzolu](https://github.com/aalonzolu)

Los cambios de otras personas entran solo por *pull request* revisado por un *committer*, y cada firma la aprueba a mano un aprobador. Las personas de la sección [Autores](#autores) colaboran en el programa sin permiso de escritura en el repositorio.

**Privacidad**

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

El programa trabaja solo con los archivos que elige el usuario: no se conecta a internet, no modifica el registro de Windows y no instala nada. Para quitarlo basta con borrar su carpeta.

Los programas `ffmpeg.exe` y `ffprobe.exe` incluidos en el ZIP vienen de la compilación *essentials* de [gyan.dev](https://www.gyan.dev/ffmpeg/builds/) y no se firman con este certificado.

## Contribuir

Las contribuciones son bienvenidas: abre un *issue* para reportar un problema o proponer una mejora, o envía un *pull request* con el cambio.

## Autores

Colaboraron en el desarrollo de este programa:

- Hugo Reyes
- Meiling Esteban
- Gildardo Choc
- Douglas López
- Julio Jimenez
- Andy Alonzo

## Licencia

El código de este programa se distribuye bajo la [licencia MIT](LICENSE): se puede usar, modificar y redistribuir libremente, también con fines comerciales, conservando el aviso de copyright.

El ZIP portable incluye `ffmpeg.exe` y `ffprobe.exe` de la compilación *essentials* de [gyan.dev](https://www.gyan.dev/ffmpeg/builds/), que son programas aparte distribuidos bajo su propia licencia GPL (incluida en `ffmpeg/LICENSE.txt`). El código fuente de FFmpeg está en [ffmpeg.org](https://ffmpeg.org/).
