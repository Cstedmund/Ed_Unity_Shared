# Ed_Unity_Shared (local package draft)

Purpose: single source for cross-project shared scripts (excluding project-specific `_Core` / `_ToolBox`).

## Rule
- Update this package first, then projects consume same version.
- Keep `.meta` files stable.
- Do NOT put `_Core` / `_ToolBox` / project-only logic here.
- `ARXR` is excluded for now (JELT-only).

## Synced in this pass
- Synced newest shared script copies across Geog/NJSCI/JELT per comparison report (manual-review items handled cautiously).
