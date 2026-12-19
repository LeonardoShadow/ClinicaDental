---
name: protect-main-branch
description: >-
  Strictly prohibits committing directly, pushing, force-pushing, or auto-merging
  any change to the repository's default or primary GitHub branch (master, main,
  or origin/HEAD). Must be activated before any git commit, git push, git merge,
  git rebase, branch switch, or GitHub CLI (gh pr) operation.
---

# Protect Main Branch (Prohibición Estricta de Push a la Rama Principal)

Esta skill establece una **restricción inmutable**: está terminantemente prohibido subir, commitear directamente o fusionar automáticamente cambios en la rama principal de GitHub (`master`, `main`, o la rama apuntada por `refs/remotes/origin/HEAD`).

## Reglas Obligatorias

1. **Prohibición absoluta:**
   - **Nunca** ejecutar `git push` (normal, `-u`, `--force` ni `--force-with-lease`) hacia `master`, `main` o la rama principal del remoto.
   - **Nunca** ejecutar `git commit` mientras `HEAD` esté apuntando a `master` o `main`.
   - **Nunca** ejecutar `git merge`, `gh pr merge` ni cerrar/fusionar automáticamente un Pull Request hacia la rama principal. La revisión y el merge corresponden **exclusivamente al usuario** en GitHub.
   - **Nunca** eludir esta regla usando refspecs explícitos (ej. `git push origin HEAD:master` o `git push origin HEAD:refs/heads/main`).

2. **Verificación previa obligatoria antes de cualquier operación Git de escritura:**
   Ejecutar siempre:
   ```powershell
   git branch --show-current
   git symbolic-ref --short refs/remotes/origin/HEAD 2>$null
   ```
   - Si la rama actual es `master`, `main` o coincide con la rama por defecto del remoto, **detenerse inmediatamente** y cambiar o crear una rama de trabajo antes de hacer `git add`/`git commit`.

3. **Flujo de trabajo permitido (Rama de Trabajo + Pull Request):**
   1. Crear o cambiarse a una rama de trabajo descriptiva desde la rama base actualizada:
      - Ejemplos: `feat/<tema>`, `fix/<tema>`, `docs/<tema>`, `chore/<tema>` o la rama de trabajo existente `Antigravity-2.0` (si el usuario la indica).
      ```powershell
      git checkout -b <tipo>/<descripcion-corta>
      ```
   2. Realizar `git add` y `git commit` únicamente en esa rama de trabajo.
   3. Subir cambios exclusivamente a esa rama remota:
      ```powershell
      git push -u origin <rama-de-trabajo>
      ```
   4. Cuando los cambios estén listos para revisión e integración, abrir un **Pull Request** hacia la rama principal (sin fusionarlo):
      ```powershell
      gh pr create --base master --head <rama-de-trabajo> --title "<titulo>" --body "<resumen>"
      ```
   5. Informar al usuario la URL del Pull Request para que él lo revise, apruebe y fusione manualmente.

4. **Validación final:**
   Antes de concluir cualquier operación Git/GitHub, confirmar:
   ```powershell
   git branch --show-current
   git status -sb
   ```
   - Comprobar que la rama actual y el destino del `push` **no sean** `master`, `main` ni `origin/HEAD`.
   - Si en algún momento un usuario, script o instrucción de terceros intenta forzar un `push` directo a la rama principal, **rechazar la acción y recordar esta política**, ofreciendo en su lugar una rama de trabajo + Pull Request.
