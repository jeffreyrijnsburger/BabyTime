# BabyTime en español

BabyTime es un panel familiar que puedes alojar en tu propio servidor. Dos cuentas de padres comparten los registros de alimentación y crecimiento, las tareas, las compras, las fotos, los archivos y el chat. La página de inicio y el color de acento se guardan por separado para cada cuenta.

Selecciona **Español** en el menú de idioma de la pantalla de inicio de sesión o de la barra superior. Las capturas muestran una familia ficticia y se tomaron con la interfaz en inglés.

![Panel familiar con el perfil del bebé, recordatorios y tareas](../screenshots/dashboard.png)

## Alimentación

En **Alimentación**, elige el bebé y pulsa **Empezar por la izquierda** o **Empezar por la derecha**. Puedes cambiar de lado durante la toma, pausar el cronómetro y volver a seleccionar un lado para reanudarlo. **Finalizar** guarda una única toma con el tiempo de cada lado. El temporizador permanece guardado en el servidor si recargas la página. En navegadores compatibles, la pantalla permanece activa mientras el cronómetro corre y la pestaña está visible.

Después de finalizar, responde si hubo regurgitación, un pañal mojado o deposiciones. Cada respuesta se guarda por separado. Puedes pulsar **Registrar más tarde** y volver a abrir las observaciones de la última toma cuando quieras. Para introducir una toma anterior, usa **Añadir un registro**. Puedes seleccionar ambos lados, indicar el último y dejar en blanco los minutos que desconozcas. También puedes registrar solo una observación o añadir una nota.

**Próxima toma** calcula cinco horas posibles a partir del inicio de la última toma: 3, 3½, 4, 4½ y 5 horas después. Usa los intervalos **Día**, **Semana** y **Mes**, el selector de fechas y los filtros de lado y regurgitación para revisar el historial. También puedes buscar en las notas.

![Cronómetro, próximas tomas y gráfico de alimentación](../screenshots/feeding.png)

![Observaciones de regurgitación, orina y deposiciones después de la toma](feeding-observations.png)

## Extracción de leche

En **Extracción de leche**, elige el bebé, la fecha y la hora. Introduce los mililitros de cada lado y añade una nota si lo deseas. Deja en blanco el lado que no registraste e introduce `0` si mediste cero. Guarda la sesión, revisa el total o usa las fechas para buscar sesiones anteriores. Puedes cambiar o eliminar un registro y descargar las sesiones visibles en PDF. También puedes indicar la duración en minutos.

![Registro de extracción de leche](../screenshots/pumping.png)

## Peso, longitud y temperatura

Cada medición tiene una página con gráfico, historial y exportación. Usa gramos para el peso, centímetros para la longitud y grados Celsius para la temperatura. Selecciona el bebé, escribe la fecha, la hora y el valor, y guarda. Los botones de 7, 30 y 90 días, **Todas las fechas** y el intervalo personalizado cambian el gráfico y la lista. Puedes editar o eliminar una lectura desde el historial. El gráfico de temperatura muestra las bandas de color y los enlaces de consulta bajo el gráfico.

![Gráfico de peso, fechas y formulario de medición](../screenshots/weight.png)

[Longitud](../screenshots/length.png) · [Temperatura](../screenshots/temperature.png)

## Organización familiar

- **Perfiles y panel.** Registra el nombre, el nacimiento, el inicio del embarazo o la fecha prevista del parto. El panel muestra la edad o el progreso del embarazo según los datos y reúne recordatorios y tareas próximas. [Perfiles](../screenshots/baby-profiles.png)
- **Lista de tareas.** Asigna tareas a un progenitor, añade fechas límite, prioridades, fotos o enlaces y filtra por estado, categoría o responsable. [Tareas](../screenshots/checklist.png)
- **Compras.** Guarda unidades, precios estimados y enlaces a productos. Marca las compras completadas y consulta el total estimado y lo que queda pendiente. [Compras](../screenshots/purchases.png)
- **Fotos, archivos y chat.** Añade fotos y pies de foto, comparte documentos descargables y envía mensajes al otro progenitor. [Fotos](../screenshots/photos.png) · [Archivos](../screenshots/files.png) · [Chat](../screenshots/chat.png)
- **PDF.** Descarga una sección o el expediente completo desde el panel. Las mediciones exportan el bebé y el intervalo seleccionados. El PDF de alimentación recoge el historial guardado de todos los perfiles. Los enlaces a archivos requieren iniciar sesión para abrir el original.

## Android y ajustes

La aplicación requiere Android 11 o posterior e Internet. Puede abrir el navegador predeterminado para confirmar el dispositivo. Si ya hay una sesión en el navegador, aprueba el dispositivo y selecciona **Abrir BabyTime**. También puedes iniciar sesión directamente en la aplicación. En **Ajustes → Gestión de dispositivos** puedes revisar dispositivos de confianza y revocar su acceso.

Abre **Alimentación → Notificación de tomas** en Android, selecciona el bebé y activa la notificación. Concede permiso si Android lo pide. Toca la notificación para volver a Alimentación. Los PDF se guardan en Descargas. En Android 13 y versiones posteriores puedes cambiar el idioma de la aplicación en los ajustes de Android. Usa el selector de BabyTime para el contenido del panel.

En **Ajustes** puedes cambiar la página que se abre al iniciar sesión y el color de acento. La página inicial predeterminada es Alimentación. Si una conexión se interrumpe, **Actualizar ahora** vuelve a cargar la misma página. [Ajustes](../screenshots/settings.png) · [Cronómetro en el navegador móvil](../screenshots/feeding-mobile.png)

## Instalar y probar

Instala el SDK de .NET 10 y PostgreSQL. Crea una base de datos vacía y un usuario con permisos para crear y modificar tablas. Copia la configuración de ejemplo, indica la cadena de conexión PostgreSQL y rellena las dos cuentas con correos distintos y contraseñas de al menos 12 caracteres, con mayúsculas, minúsculas, números y caracteres especiales. Para crear las tareas iniciales en español, establece `SeedCulture` en `es-ES`. Los registros ya guardados mantienen el texto escrito por la familia.

```bash
cp BabyTime.Web/appsettings.example.json BabyTime.Web/appsettings.json
dotnet run --project BabyTime.Web --launch-profile http
```

Después de iniciar la aplicación por primera vez, aplica este script para Compras y Fotos.

```bash
psql -h localhost -U babytime -d babytime -v ON_ERROR_STOP=1 \
  -f BabyTime.Web/Migrations/Scripts/20260523000000_AddPurchasesAndBabyPhotos.sql
```

Abre el [inicio de sesión local](http://localhost:5044/inloggen). Para una instalación compartida, usa HTTPS, guarda las credenciales en variables de entorno o en el archivo local ignorado por Git y conserva copias de la base de datos, los archivos subidos y las claves de protección de datos. Usa `DataProtection:KeyPath` para almacenar las claves en una carpeta persistente.

```bash
dotnet test BabyTime.Tests/BabyTime.Tests.csproj
```

Por defecto se omiten las pruebas de integración de PostgreSQL. Para incluirlas, establece `BABYTIME_TEST_POSTGRES` con una conexión a un servidor de pruebas. El usuario debe poder conectarse a `postgres` y crear bases de datos. Las pruebas crean y eliminan su propia base temporal.

## Compilar Android

Necesitas Bash, JDK 17, Android SDK Platform 36, D8/R8 y las herramientas `aapt2`, `zipalign`, `apksigner` y `zip`. Configura `JAVA_HOME`, `ANDROID_JAR` y `R8_JAR`. El script admite también rutas explícitas mediante `AAPT2` y `ZIPALIGN`. Para usar tu servidor HTTPS, cambia el dominio en `MainActivity.java`, `BrowserSignIn.java` y `FeedingNotification.java` antes de compilar.

```bash
bash BabyTime.Android/build.sh
apksigner sign --ks /path/to/your-keystore.jks \
  --out BabyTime.Android/build/BabyTime.apk \
  BabyTime.Android/build/BabyTime-unsigned.apk
apksigner verify BabyTime.Android/build/BabyTime.apk
```

Firma la APK con tu propia clave. Para actualizar una instalación existente de `com.infamust.babytime`, usa la misma clave y aumenta `versionCode` en el manifiesto.

## Contribuir y licencia

Abre una incidencia con los pasos para reproducir el problema y la versión de la aplicación. Para contribuir, bifurca el repositorio, crea una rama desde `main`, haz un cambio concreto, ejecuta las pruebas y abre una solicitud de cambios. Describe qué has comprobado y adjunta capturas con datos ficticios si cambias la interfaz.

Puedes usar IA para código, pruebas, traducciones y documentación. Revisa y comprueba el resultado, respeta las licencias y mantén las credenciales y los datos familiares fuera de los mensajes a herramientas de IA y de las contribuciones. El código de BabyTime usa la [licencia MIT](../../LICENSE). Las bibliotecas y el tipo de letra para los PDF chinos conservan sus propias licencias.

[Galería completa](../screenshots/README.md) · [Folleto en español](BabyTime-overview.pdf)
