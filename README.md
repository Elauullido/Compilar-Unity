# Compilar juegos de Unity con GitHub

## Qué debe traer el .zip
El **proyecto** de Unity: carpetas `Assets`, `Packages` y `ProjectSettings`.
Un juego ya compilado (.apk, .exe) no sirve. La escena debe estar en Build Settings.

## Preparación (una sola vez)
1. El repositorio debe ser **público** para usar Pages gratis, así que tu .zip también será visible.
2. El compilador ya está en `.github/workflows/compilar.yml`.
3. Crea una cuenta gratis en id.unity.com (se puede desde el celular). Debes tener contraseña propia, no solo entrar con Google; usa letras y números, sin símbolos.
4. En el repositorio: Settings > Secrets and variables > Actions. Crea `UNITY_EMAIL` y `UNITY_PASSWORD`.
5. Settings > Pages > Source: **GitHub Actions**.

## Cada vez que quieras compilar (sirve desde el celular)
1. Releases > Draft a new release, crea un tag (ej. `v1`), adjunta tu .zip y publica.
2. Actions > Compilar juego Unity > Run workflow.
3. Cuando termine, abre `https://elauullido.github.io/Compilar-Unity/`.

## Límites
- Compila solo proyectos tuyos o de confianza: su código se ejecuta con acceso a tus credenciales de Unity.
- En el celular, un juego que solo usa teclado o mouse no se podrá controlar bien, y los juegos pesados pueden fallar.
- El .exe se genera con Mono; los proyectos que exigen IL2CPP pueden fallar.
- Si algo falla, el registro en Actions muestra el error.
