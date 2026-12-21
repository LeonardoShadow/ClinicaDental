---
name: no-unapproved-subagents
description: >-
  Strictly prohibits invoking, defining, or launching any subagent, swarm, or
  multi-agent workflow without explicit prior permission from the user. Must be
  activated before any invoke_subagent, define_subagent, swarm, or run_workflow call.
---

# No Unapproved Subagents (Prohibición Estricta de Subagentes sin Permiso)

Esta skill establece una **restricción inmutable**: está terminantemente prohibido invocar, definir o lanzar subagentes, enjambres (`swarm`) o flujos multi-agente (`run_workflow`) sin autorización explícita previa del usuario.

## Reglas Obligatorias

1. **Prohibición absoluta:**
   - **Nunca** llamar a `invoke_subagent` (incluyendo `research`, `browser`, `image-generator`, `autofix`, `code-reviewer`, `self`, o cualquier otro).
   - **Nunca** llamar a `define_subagent`, `swarm` ni `run_workflow`.
   - **No** asumir permiso implícito por complejidad, tamaño de tarea o sugerencias de otras skills/herramientas.

2. **Única excepción:**
   - Solo se permite si el usuario lo solicita o aprueba **explícitamente** en su mensaje (por ejemplo: *"usa un subagente"*, *"puedes delegar esto al browser/image-generator"*, *"sí, lánzalo"*).

3. **Qué hacer en su lugar:**
   - Ejecutar la tarea directamente con las herramientas propias del agente principal (`read_file`, `edit_file`, `write_file`, `run_command`, herramientas MCP, etc.).
   - Si una tarea realmente requiere un subagente (por ejemplo, generar una imagen o interactuar con un navegador), **preguntar primero al usuario** en texto claro y esperar su confirmación antes de invocarlo.
