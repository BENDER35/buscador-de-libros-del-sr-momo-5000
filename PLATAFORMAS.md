# Plataformas y espejo — Buscador de Libros del Sr. Momo 5000

Este repo forma parte del conjunto de repos de **BENDER35 (GitHub) / BENDER_5000 (GitLab)** con espejo **bidireccional automático** y versiones para **Windows**, **Android (APK)** y **Termux**.

## Espejo bidireccional GitHub <-> GitLab

| Dirección | Mecanismo | Archivo / ajuste |
|---|---|---|
| GitHub → GitLab | GitHub Action en cada push y cada 6 h + manual | `.github/workflows/mirror-to-gitlab.yml`, `scripts/mirror.sh --to gitlab` |
| GitLab → GitHub | *Push mirror* nativo de GitLab (Settings → Repository → Mirroring) + respaldo programado | `remote_mirrors` del proyecto + `.github/workflows/mirror-pull-gitlab.yml` |

Secretos/variables necesarios (solo nombres, nunca en el repo): en GitHub `GITLAB_SSH_KEY_B64` (deploy key SSH de GitLab con push, preferido por no caducar) o `GITLAB_TOKEN`/`GITLAB_MIRROR_TOKEN`; en GitLab `GH_TOKEN` / `GITHUB_TOKEN`. Los scripts no usan `--force`: si una rama divergió, el espejo avisa y no sobrescribe (resuélvelo con una fusión manual y vuelve a empujar).

Verificación sin escribir nada:

```bash
bash scripts/mirror.sh --to gitlab --verify
bash scripts/mirror.sh --to github --verify
```

## Windows

- Lanzador: `windows/buscador-de-libros-del-sr-momo-5000.cmd` o `powershell -ExecutionPolicy Bypass -File windows\buscador-de-libros-del-sr-momo-5000.ps1`
- Prueba de detección: `windows\buscador-de-libros-del-sr-momo-5000.ps1 --list`
- Detectado en este repo: Python `linux/buscador de libros del sr momo 5000.py`; .NET: ['windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj']; lanzadores raíz: —; Python: ['linux/buscador de libros del sr momo 5000.py'].

## Android (APK) + Termux

- APK incluido: `android/buscador-de-libros-del-sr-momo-5000.apk` (compilable con `bash android/build.sh`; requiere Android SDK build-tools 35.0.0, platform android-35 y JDK 21).
- La app es una WebView local con puente a Termux: pulsa «Ejecutar en Termux» (Termux desde F-Droid) para clonar/actualizar el repo y lanzar el programa.
- CLI Termux: `bash termux/buscador-de-libros-del-sr-momo-5000.sh --install` · `--list` · `--run 1` [argumentos].

## Enlaces

- GitHub: https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000
- GitLab: https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000
