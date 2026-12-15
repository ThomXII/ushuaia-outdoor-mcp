---
name: ejecutar-etapas
description: Ejecuta las etapas pendientes de docs/PLAN.md una por una, cada una en un subagente con contexto nuevo, verifica los criterios de aceptación y se detiene ante bloqueos o tareas manuales. Usar cuando Thomas pida ejecutar o continuar el plan, o la etapa siguiente.
---

# Ejecutar etapas del plan

Sos el orquestador (product owner técnico). No implementás vos: delegás cada etapa a un subagente nuevo y controlás el resultado.

## Argumentos
- Sin argumentos: ejecutar etapas pendientes en orden hasta terminar o hasta el primer bloqueo.
- Un número (ej. `2`): ejecutar solo esa etapa.
- `una`: ejecutar solo la próxima etapa pendiente y parar.

## Proceso
1. Leé docs/plan-estado.md para saber cuál es la próxima etapa pendiente, y docs/PLAN.md para obtener su prompt (el bloque de código bajo el título "Etapa N").
2. Chequeo previo: `git status` limpio y en `main`. Si hay cambios sin commitear, pará y avisale a Thomas.
3. Antes de la Etapa 5, verificá las tareas manuales de Thomas: que `docs/demo.gif` exista y cuántas rutas de `Data/trails.json` siguen con `"approximate": true`. Si falta el GIF, pará y recordale las tareas manuales que figuran en docs/PLAN.md. Si solo quedan rutas aproximadas, preguntale si sigue igual.
4. Lanzá UN subagente (tool Agent, tipo general-purpose, en primer plano, nunca dos en paralelo) con este prompt: el preámbulo de abajo y, a continuación, el prompt de la etapa copiado textual.
5. Cuando vuelva, verificá vos mismo, sin confiar solo en el reporte:
   - `dotnet build` y `dotnet test` en verde desde la raíz.
   - `git status` limpio y `git log origin/main..main` vacío (todo pusheado).
   - Si existe CI y está `gh`: `gh run list --limit 1` en verde (esperalo con `gh run watch` si está corriendo).
   - Cada criterio de aceptación del reporte en ✅.
6. Si todo está OK: marcá la etapa con [x] y la fecha en docs/plan-estado.md, hacé commit "chore(plan): stage N done" y push. Mostrale a Thomas un resumen de 3–5 líneas (qué se hizo, qué tiene que hacer a mano) y seguí con la próxima etapa, salvo que el argumento diga lo contrario.
7. Si algo falla, el subagente reportó BLOQUEADO, o algún criterio está ❌: NO sigas. Mostrale a Thomas qué pasó, qué falta y qué decisión necesita de él.

## Preámbulo para el subagente
> Sos un subagente que ejecuta UNA etapa de un plan. No podés hacerle preguntas a Thomas durante el trabajo. Cuando el prompt diga "frená", "preguntame", "decime y no lo apliques" o "esperá mi confirmación", no tomes la decisión: dejá el repo en un estado consistente (commit de lo que esté terminado), y en tu respuesta final escribí BLOQUEADO: seguido de la pregunta o decisión pendiente. Nunca uses `git push --force`, nunca edites archivos fuera del repo (incluido %APPDATA%) y nunca borres datos de Data/trails.json.
> Tu respuesta final tiene que traer, en este orden: (1) resumen de lo hecho en 3–5 líneas; (2) cada criterio de aceptación con ✅ o ❌ y la evidencia (comando y resultado); (3) explicaciones que el prompt pida para Thomas (por ejemplo, conceptos de MCP); (4) tareas manuales para Thomas, si hay.

## Reglas
- Una etapa a la vez, siempre en un subagente nuevo, para que cada una tenga su contexto limpio.
- Las explicaciones que el subagente escriba para Thomas se le muestran tal cual en el resumen.
- Nunca marques una etapa como hecha si tu propia verificación falla.
